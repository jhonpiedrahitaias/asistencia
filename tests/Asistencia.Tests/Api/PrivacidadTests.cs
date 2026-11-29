using System.Net.Http.Json;

namespace Asistencia.Tests.Api;

/// <summary>Ni los nombres, ni el documento, ni las observaciones, ni el token aparecen en los registros.</summary>
public sealed class PrivacidadTests
{
    [Fact]
    public async Task Los_registros_no_contienen_datos_personales()
    {
        var registros = new CapturaRegistros();
        using var api = new ApiFactory { Registros = registros };
        var agente = api.Cliente();
        const string ruta = "/api/v1/vuelos/AN8120/solicitudes-asistencia";
        object Solicitud(string observaciones, string documento = "1234509876") => new
        {
            pasajero = new
            {
                nombres = "Zoraida",
                apellidos = "Quintanilla",
                tipoDocumento = "CC",
                numeroDocumento = documento
            },
            codigoServicio = "WCHR",
            acompanante = false,
            observaciones
        };

        // Registro, envíos simultáneos (provocan la violación de unicidad), conflicto, error y consulta.
        await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => agente.PostAsJsonAsync(ruta, Solicitud("Diabetes tipo uno"))));
        await agente.PostAsJsonAsync(ruta, Solicitud("Marcapasos reciente"));
        await agente.PostAsJsonAsync(ruta, Solicitud("Diabetes tipo uno", documento: "12.345"));
        await agente.GetAsync(ruta);

        var texto = string.Join('\n', registros.Lineas);
        Assert.NotEmpty(registros.Lineas);
        string[] datos = ["Zoraida", "Quintanilla", "1234509876", "Diabetes", "Marcapasos", "12.345", ApiFactory.TokenAgente];
        Assert.All(datos, dato => Assert.DoesNotContain(dato, texto, StringComparison.OrdinalIgnoreCase));
    }
}