using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Asistencia.Tests.Api;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Asistencia.Tests.Rendimiento;

// Las mediciones corren solas, sin otras pruebas al tiempo.
[CollectionDefinition(Nombre, DisableParallelization = true)]
public sealed class ColeccionRendimiento
{
    public const string Nombre = "Rendimiento";
}

/// <summary>
/// Sección 6: consulta de 412 solicitudes en p95 ≤ 300 ms con 14 tabletas; registro en p95 ≤ 400 ms.
/// Usa un servidor Kestrel real en esta máquina y no mide el calentamiento.
/// Consulta: las 14 piden sin pausa (en operación es una vez cada 5 s).
/// Registro: las 14 consultan y registran cada 0,5 s (10 veces el ritmo de consulta real).
/// </summary>
[Collection(ColeccionRendimiento.Nombre)]
[Trait("Categoria", "Rendimiento")]
public sealed class RendimientoTests(ITestOutputHelper salida)
{
    private const int Tabletas = 14;
    private const string Ruta = "/api/v1/vuelos/AN8120/solicitudes-asistencia";

    [Fact]
    public async Task La_consulta_de_412_solicitudes_cumple_el_p95()
    {
        using var api = new ApiFactory { SolicitudesSinteticas = 412 };
        using var navegador = Iniciar(api);
        // Calentamiento (no se mide): compila el código y prepara los hilos para 14 peticiones a la vez.
        await Medir(Tabletas, repeticiones: 2, async (_, _) => await navegador.GetByteArrayAsync(Ruta));
        using (var lista = JsonDocument.Parse(await navegador.GetByteArrayAsync(Ruta)))
        {
            Assert.Equal(412, lista.RootElement.GetProperty("elementos").GetArrayLength());
        }

        var tiempos = await Medir(Tabletas, repeticiones: 20, async (_, _) =>
            await navegador.GetByteArrayAsync(Ruta));

        var sinComprimir = await Bytes(api, comprimido: false);
        var comprimido = await Bytes(api, comprimido: true);
        Informar("GET con 412 solicitudes", tiempos, $"{sinComprimir} bytes, {comprimido} con Brotli");
        Assert.True(Percentil(tiempos, 0.95) <= 300, "El p95 de la consulta supera 300 ms.");
    }

    [Fact]
    public async Task El_registro_cumple_el_p95_mientras_las_tabletas_consultan()
    {
        using var api = new ApiFactory { SolicitudesSinteticas = 412 };
        using var navegador = Iniciar(api);
        var ritmo = TimeSpan.FromMilliseconds(500);

        async Task Registrar(int tableta, int i)
        {
            var respuesta = await navegador.PostAsJsonAsync(Ruta, new
            {
                pasajero = new
                {
                    nombres = "Prueba",
                    apellidos = "Carga",
                    tipoDocumento = "CC",
                    numeroDocumento = $"{2_000_000_000L + tableta * 100 + i}"
                },
                codigoServicio = "WCHR",
                acompanante = false,
                observaciones = "Medición de rendimiento"
            });
            Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        }

        // Calentamiento (no se mide): una tanda de registros y de consultas.
        await Medir(Tabletas, repeticiones: 1, (tableta, _) => Registrar(tableta, 99));
        await Medir(Tabletas, repeticiones: 1, async (_, _) => await navegador.GetByteArrayAsync(Ruta));

        using var fin = new CancellationTokenSource();
        var consultas = Task.WhenAll(Enumerable.Range(0, Tabletas)
            .Select(tableta => Consultar(navegador, ritmo * tableta / Tabletas, ritmo, fin.Token)));

        var tiempos = await Medir(Tabletas, repeticiones: 10, Registrar, ritmo);

        await fin.CancelAsync();
        await consultas;
        Informar("POST de registro", tiempos, "con las 14 tabletas consultando");
        Assert.True(Percentil(tiempos, 0.95) <= 400, "El p95 del registro supera 400 ms.");
    }

    private static async Task Consultar(HttpClient navegador, TimeSpan desfase, TimeSpan ritmo, CancellationToken fin)
    {
        try
        {
            await Task.Delay(desfase, fin);
            while (!fin.IsCancellationRequested)
            {
                await navegador.GetByteArrayAsync(Ruta, fin);
                await Task.Delay(ritmo, fin);
            }
        }
        catch (OperationCanceledException)
        {
            // Terminó la medición.
        }
    }

    private static HttpClient Iniciar(ApiFactory api)
    {
        api.UseKestrel(0); // servidor real en un puerto libre (novedad de .NET 10)
        api.StartServer();

        return Cliente(api, DecompressionMethods.Brotli);
    }

    private static HttpClient Cliente(ApiFactory api, DecompressionMethods descompresion)
    {
        var direccion = api.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.First();
        var cliente = new HttpClient(new SocketsHttpHandler { AutomaticDecompression = descompresion })
        {
            BaseAddress = new Uri(direccion)
        };
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", ApiFactory.TokenAgente);

        return cliente;
    }

    // Sin descompresión automática se mide lo que viaja por la red.
    private static async Task<int> Bytes(ApiFactory api, bool comprimido)
    {
        using var cliente = Cliente(api, DecompressionMethods.None);
        if (comprimido)
        {
            cliente.DefaultRequestHeaders.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));
        }

        return (await cliente.GetByteArrayAsync(Ruta)).Length;
    }

    // Cada tableta repite la operación; con ritmo, empiezan escalonadas y esperan entre una y otra.
    private static async Task<double[]> Medir(
        int concurrencia,
        int repeticiones,
        Func<int, int, Task> operacion,
        TimeSpan ritmo = default)
    {
        var tiempos = new ConcurrentBag<double>();
        await Task.WhenAll(Enumerable.Range(0, concurrencia).Select(async tableta =>
        {
            await Task.Delay(ritmo * tableta / concurrencia);
            for (var i = 0; i < repeticiones; i++)
            {
                var cronometro = Stopwatch.StartNew();
                await operacion(tableta, i);
                tiempos.Add(cronometro.Elapsed.TotalMilliseconds);
                await Task.Delay(ritmo);
            }
        }));

        return [.. tiempos.Order()];
    }

    private static double Percentil(double[] ordenados, double percentil) =>
        ordenados[(int)Math.Ceiling(percentil * ordenados.Length) - 1];

    private void Informar(string titulo, double[] tiempos, string detalle) => salida.WriteLine(
        $"{titulo}: {tiempos.Length} peticiones, {Tabletas} simultáneas | p50 {Percentil(tiempos, 0.50):F1} ms | " +
        $"p95 {Percentil(tiempos, 0.95):F1} ms | máx {tiempos[^1]:F1} ms | {detalle}");
}