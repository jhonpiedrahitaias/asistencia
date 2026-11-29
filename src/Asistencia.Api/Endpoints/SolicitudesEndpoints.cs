using System.Security.Claims;
using System.Text.Json;
using Asistencia.Api.Errores;
using Asistencia.Api.Seguridad;
using Asistencia.Application.Solicitudes;

namespace Asistencia.Api.Endpoints;

/// <summary>Adaptador de entrada HTTP: traduce la petición, llama al caso de uso y traduce la respuesta.</summary>
public static class SolicitudesEndpoints
{
    public static void MapSolicitudes(this IEndpointRouteBuilder rutas)
    {
        var grupo = rutas.MapGroup("/api/v1/vuelos/{codigoVuelo}/solicitudes-asistencia");

        grupo.MapPost("", RegistrarAsync).RequireAuthorization(Politicas.Registrar);
        grupo.MapGet("", ConsultarAsync);
    }

    private static async Task<IResult> RegistrarAsync(
        string codigoVuelo,
        HttpRequest peticion,
        ClaimsPrincipal principal,
        RegistrarSolicitud casoDeUso,
        ILoggerFactory registros,
        CancellationToken cancelacion)
    {
        // El cuerpo se lee aquí para responder los errores de formato con la forma del contrato.
        SolicitudEntrada? entrada;
        try
        {
            entrada = await peticion.ReadFromJsonAsync<SolicitudEntrada>(cancelacion);
        }
        catch (JsonException error)
        {
            return RespuestasError.CuerpoIlegible(error.Path);
        }
        catch (InvalidOperationException)
        {
            return RespuestasError.CuerpoIlegible(null); // Content-Type distinto de JSON
        }

        if (entrada is null)
        {
            return RespuestasError.CuerpoIlegible(null);
        }

        var resultado = await casoDeUso.EjecutarAsync(principal.AUsuario(), codigoVuelo, entrada, cancelacion);
        if (resultado.Fallo is { } fallo)
        {
            return RespuestasError.Desde(fallo);
        }

        var solicitud = resultado.Valor!;

        // Registro operativo sin datos del pasajero.
        registros.CreateLogger("Solicitudes").LogInformation(
            "Solicitud {Id} del vuelo {Vuelo} atendida para {Usuario}",
            solicitud.Id, solicitud.CodigoVuelo, principal.Identity?.Name);

        return Results.Json(solicitud, statusCode: StatusCodes.Status201Created);
    }

    private static async Task<IResult> ConsultarAsync(
        string codigoVuelo,
        ClaimsPrincipal principal,
        ConsultarSolicitudes casoDeUso,
        CancellationToken cancelacion)
    {
        var resultado = await casoDeUso.EjecutarAsync(principal.AUsuario(), codigoVuelo, cancelacion);

        return resultado.Fallo is { } fallo
            ? RespuestasError.Desde(fallo)
            : Results.Json(resultado.Valor);
    }
}