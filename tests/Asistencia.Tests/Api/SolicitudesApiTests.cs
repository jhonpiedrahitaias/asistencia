using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Asistencia.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Asistencia.Tests.Api;

public sealed class SolicitudesApiTests
{
    private const string Charter = "AN8120";

    private static string Ruta(string vuelo) => $"/api/v1/vuelos/{vuelo}/solicitudes-asistencia";

    private static object Solicitud(
        string documento = "1036654821",
        string servicio = "WCHS",
        string observaciones = "Viaja con silla propia plegable.") => new
        {
            pasajero = new
            {
                nombres = "María José",
                apellidos = "Ñañez Ortiz",
                tipoDocumento = "CC",
                numeroDocumento = documento
            },
            codigoServicio = servicio,
            acompanante = true,
            observaciones
        };

    // Se lee como texto para poder revisar el mismo cuerpo más de una vez.
    private static async Task<JsonElement> Cuerpo(HttpResponseMessage respuesta) =>
        JsonSerializer.Deserialize<JsonElement>(await respuesta.Content.ReadAsStringAsync());

    private static async Task<int> Total(HttpClient cliente, string vuelo) =>
        (await cliente.GetFromJsonAsync<JsonElement>(Ruta(vuelo))).GetProperty("elementos").GetArrayLength();

    private static async Task Esperar(HttpResponseMessage respuesta, HttpStatusCode estado, string codigo)
    {
        Assert.Equal(estado, respuesta.StatusCode);
        Assert.Equal(codigo, (await Cuerpo(respuesta)).GetProperty("codigo").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("token-inventado")]
    public async Task Sin_un_token_valido_responde_401(string? token)
    {
        using var api = new ApiFactory();

        var respuesta = await api.Cliente(token).GetAsync(Ruta(Charter));

        await Esperar(respuesta, HttpStatusCode.Unauthorized, "NO_AUTENTICADO");
    }

    [Fact]
    public async Task El_coordinador_consulta_todos_los_vuelos_pero_no_registra()
    {
        using var api = new ApiFactory();
        var coordinador = api.Cliente(ApiFactory.TokenCoordinador);

        var consulta = await coordinador.GetAsync(Ruta("VP2207"));
        var registro = await coordinador.PostAsJsonAsync(Ruta(Charter), Solicitud());

        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        await Esperar(registro, HttpStatusCode.Forbidden, "SIN_PERMISO");
    }

    [Fact]
    public async Task El_agente_no_opera_vuelos_de_otra_aerolinea()
    {
        using var api = new ApiFactory();
        var agente = api.Cliente();

        var consulta = await agente.GetAsync(Ruta("VP2207"));
        var registro = await agente.PostAsJsonAsync(Ruta("VP2207"), Solicitud());

        await Esperar(consulta, HttpStatusCode.Forbidden, "SIN_PERMISO");
        await Esperar(registro, HttpStatusCode.Forbidden, "SIN_PERMISO");
    }

    [Fact]
    public async Task Un_vuelo_que_no_existe_responde_404()
    {
        using var api = new ApiFactory();
        var agente = api.Cliente();

        await Esperar(await agente.GetAsync(Ruta("AN0000")), HttpStatusCode.NotFound, "VUELO_NO_EXISTE");
        await Esperar(
            await agente.PostAsJsonAsync(Ruta("AN0000"), Solicitud()),
            HttpStatusCode.NotFound,
            "VUELO_NO_EXISTE");
    }

    [Fact]
    public async Task Un_vuelo_cerrado_no_admite_solicitudes()
    {
        using var api = new ApiFactory();

        var respuesta = await api.Cliente().PostAsJsonAsync(Ruta("AN4501"), Solicitud());

        await Esperar(respuesta, HttpStatusCode.UnprocessableEntity, "VUELO_CERRADO");
    }

    [Fact]
    public async Task Registrar_responde_201_con_documento_enmascarado_y_observaciones_literales()
    {
        using var api = new ApiFactory();
        var solicitud = new
        {
            pasajero = new { nombres = "Liam", apellidos = "O'Connor", tipoDocumento = "PA", numeroDocumento = "XK4827731" },
            codigoServicio = "BLND",
            acompanante = false,
            observaciones = "Prefiere indicaciones verbales <sin perro guía>."
        };

        var respuesta = await api.Cliente().PostAsJsonAsync(Ruta(Charter), solicitud);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var texto = await respuesta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("XK4827731", texto);

        var creada = JsonDocument.Parse(texto).RootElement;
        Assert.StartsWith("SA-", creada.GetProperty("id").GetString());
        Assert.Equal(Charter, creada.GetProperty("codigoVuelo").GetString());
        Assert.Equal("CONFIRMADA", creada.GetProperty("estado").GetString());
        Assert.Equal("2026-11-28T10:00:00-05:00", creada.GetProperty("registradaEn").GetString());
        Assert.Equal("Liam O'Connor", creada.GetProperty("pasajero").GetProperty("nombreCompleto").GetString());
        Assert.Equal("PA •••••7731", creada.GetProperty("pasajero").GetProperty("documentoEnmascarado").GetString());
        Assert.Equal(solicitud.observaciones, creada.GetProperty("observaciones").GetString());
    }

    [Theory]
    [InlineData("AN8120", "CONFIRMADA")]     // STD T+60 h
    [InlineData("AN4512", "MEJOR_ESFUERZO")] // STD T+20 h
    [InlineData("AN4518", "MEJOR_ESFUERZO")] // STD T+47 h aunque la ETD sea T+50 h
    public async Task El_estado_se_calcula_contra_la_salida_programada(string vuelo, string estado)
    {
        using var api = new ApiFactory();

        var respuesta = await api.Cliente().PostAsJsonAsync(Ruta(vuelo), Solicitud());

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal(estado, (await Cuerpo(respuesta)).GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Los_datos_invalidos_se_informan_campo_por_campo()
    {
        using var api = new ApiFactory();

        var respuesta = await api.Cliente().PostAsJsonAsync(
            Ruta(Charter),
            new { pasajero = new { nombres = "Ana2", tipoDocumento = "CC", numeroDocumento = "12" } });

        await Esperar(respuesta, HttpStatusCode.BadRequest, "VALIDACION");
        var campos = (await Cuerpo(respuesta)).GetProperty("campos").EnumerateArray()
            .Select(campo => campo.GetProperty("campo").GetString());
        Assert.Equal(
            ["acompanante", "codigoServicio", "pasajero.apellidos", "pasajero.nombres", "pasajero.numeroDocumento"],
            campos.Order());
    }

    [Theory]
    [InlineData("{", "application/json", null)]
    [InlineData("""{"acompanante":"si"}""", "application/json", "acompanante")]
    [InlineData("hola", "text/plain", null)]
    public async Task Un_cuerpo_ilegible_responde_400_con_la_forma_del_contrato(
        string cuerpo, string tipo, string? campo)
    {
        using var api = new ApiFactory();

        var respuesta = await api.Cliente().PostAsync(Ruta(Charter), new StringContent(cuerpo, Encoding.UTF8, tipo));

        await Esperar(respuesta, HttpStatusCode.BadRequest, "VALIDACION");
        var campos = (await Cuerpo(respuesta)).GetProperty("campos").EnumerateArray()
            .Select(c => c.GetProperty("campo").GetString());
        Assert.Equal(campo is null ? [] : [campo], campos);
    }

    [Fact]
    public async Task Reenviar_lo_mismo_devuelve_la_solicitud_original_sin_duplicarla()
    {
        using var api = new ApiFactory();
        var agente = api.Cliente();

        var primera = await Cuerpo(await agente.PostAsJsonAsync(Ruta(Charter), Solicitud()));
        api.Reloj.Advance(TimeSpan.FromSeconds(10));
        var reenvio = await agente.PostAsJsonAsync(Ruta(Charter), Solicitud());

        Assert.Equal(HttpStatusCode.Created, reenvio.StatusCode);
        var segunda = await Cuerpo(reenvio);
        Assert.Equal(primera.GetProperty("id").GetString(), segunda.GetProperty("id").GetString());
        Assert.Equal(
            primera.GetProperty("registradaEn").GetString(),
            segunda.GetProperty("registradaEn").GetString());
        Assert.Equal(1, await Total(agente, Charter));
    }

    [Fact]
    public async Task El_mismo_pasajero_y_servicio_con_otros_datos_responde_409()
    {
        using var api = new ApiFactory();
        var agente = api.Cliente();
        await agente.PostAsJsonAsync(Ruta(Charter), Solicitud());

        var respuesta = await agente.PostAsJsonAsync(Ruta(Charter), Solicitud(observaciones: "Otra nota"));

        await Esperar(respuesta, HttpStatusCode.Conflict, "SOLICITUD_DUPLICADA");
        Assert.Equal(1, await Total(agente, Charter));
    }

    [Fact]
    public async Task El_mismo_pasajero_puede_pedir_otro_servicio()
    {
        using var api = new ApiFactory();
        var agente = api.Cliente();
        await agente.PostAsJsonAsync(Ruta(Charter), Solicitud(servicio: "WCHR"));

        var respuesta = await agente.PostAsJsonAsync(Ruta(Charter), Solicitud(servicio: "DEAF"));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal(2, await Total(agente, Charter));
    }

    [Fact]
    public async Task Diez_envios_simultaneos_crean_una_sola_solicitud()
    {
        using var api = new ApiFactory();
        var agente = api.Cliente();

        var respuestas = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(_ => agente.PostAsJsonAsync(Ruta(Charter), Solicitud())));

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var ids = await Task.WhenAll(respuestas.Select(async r => (await Cuerpo(r)).GetProperty("id").GetString()));
        Assert.Single(ids.Distinct());
        Assert.Equal(1, await Total(agente, Charter));
    }

    [Fact]
    public async Task Tras_la_salida_se_reconoce_el_reenvio_y_se_rechaza_lo_nuevo()
    {
        using var api = new ApiFactory();
        var agente = api.Cliente();
        await agente.PostAsJsonAsync(Ruta(Charter), Solicitud());
        using (var alcance = api.Services.CreateScope())
        {
            var db = alcance.ServiceProvider.GetRequiredService<AsistenciaDbContext>();
            (await db.Vuelos.SingleAsync(v => v.Codigo == Charter)).MarcarSalida();
            await db.SaveChangesAsync();
        }

        var reenvio = await agente.PostAsJsonAsync(Ruta(Charter), Solicitud());
        var nueva = await agente.PostAsJsonAsync(Ruta(Charter), Solicitud(documento: "99999999"));

        Assert.Equal(HttpStatusCode.Created, reenvio.StatusCode);
        await Esperar(nueva, HttpStatusCode.UnprocessableEntity, "VUELO_CERRADO");
    }

    [Fact]
    public async Task La_consulta_muestra_primero_lo_mas_reciente_y_no_se_guarda_en_cache()
    {
        using var api = new ApiFactory { SolicitudesSinteticas = 3 };
        var agente = api.Cliente();
        await agente.PostAsJsonAsync(Ruta(Charter), Solicitud());

        var respuesta = await agente.GetAsync(Ruta("an8120")); // el código no distingue mayúsculas

        Assert.True(respuesta.Headers.CacheControl!.NoStore);
        var elementos = (await Cuerpo(respuesta)).GetProperty("elementos");
        Assert.Equal(4, elementos.GetArrayLength());
        Assert.Equal(
            "María José Ñañez Ortiz",
            elementos[0].GetProperty("pasajero").GetProperty("nombreCompleto").GetString());
        Assert.DoesNotContain("1036654821", elementos.GetRawText());
    }
}