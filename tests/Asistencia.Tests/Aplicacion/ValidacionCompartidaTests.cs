using System.Text.Json;
using Asistencia.Application.Solicitudes;

namespace Asistencia.Tests.Aplicacion;

/// <summary>
/// Los casos viven en contratos/casos-validacion.json. El cliente web usará el mismo archivo,
/// así se comprueba que las dos capas aceptan y rechazan exactamente lo mismo.
/// </summary>
public sealed class ValidacionCompartidaTests
{
    private static readonly Dictionary<string, Caso> Casos = Cargar();

    public static TheoryData<string> Nombres => [.. Casos.Keys];

    [Theory]
    [MemberData(nameof(Nombres))]
    public void Cada_caso_marca_los_campos_esperados(string nombre)
    {
        var caso = Casos[nombre];

        var (datos, errores) = ValidadorSolicitud.Validar(caso.Solicitud);

        Assert.Equal(caso.CamposConError.Order(), errores.Select(error => error.Campo).Order());
        Assert.Equal(caso.CamposConError.Count == 0, datos is not null);
    }

    private static Dictionary<string, Caso> Cargar()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Ruta(carpeta.FullName)))
        {
            carpeta = carpeta.Parent;
        }

        var json = File.ReadAllText(Ruta(carpeta?.FullName
            ?? throw new FileNotFoundException("No se encontró contratos/casos-validacion.json.")));

        return JsonSerializer.Deserialize<Archivo>(json, JsonSerializerOptions.Web)!
            .Casos.ToDictionary(caso => caso.Nombre);

        static string Ruta(string raiz) => Path.Combine(raiz, "contratos", "casos-validacion.json");
    }

    private sealed record Archivo(List<Caso> Casos);

    private sealed record Caso(string Nombre, SolicitudEntrada Solicitud, List<string> CamposConError);
}