using Asistencia.Application.Comun;

namespace Asistencia.Api.Errores;

/// <summary>El cuerpo de error del contrato.</summary>
public sealed record ErrorRespuesta(string Codigo, string Mensaje, IReadOnlyList<ErrorCampo> Campos);

/// <summary>Único lugar que traduce fallos a HTTP. Los mensajes nunca repiten lo que se envió.</summary>
public static class RespuestasError
{
    public static IResult Desde(Fallo fallo)
    {
        var (estado, codigo) = fallo.Tipo switch
        {
            TipoFallo.Validacion => (StatusCodes.Status400BadRequest, "VALIDACION"),
            TipoFallo.SinPermiso => (StatusCodes.Status403Forbidden, "SIN_PERMISO"),
            TipoFallo.VueloNoExiste => (StatusCodes.Status404NotFound, "VUELO_NO_EXISTE"),
            TipoFallo.VueloCerrado => (StatusCodes.Status422UnprocessableEntity, "VUELO_CERRADO"),
            TipoFallo.SolicitudDuplicada => (StatusCodes.Status409Conflict, "SOLICITUD_DUPLICADA"),
            _ => throw new ArgumentOutOfRangeException(nameof(fallo))
        };

        return Results.Json(new ErrorRespuesta(codigo, fallo.Mensaje, fallo.Campos), statusCode: estado);
    }

    /// <summary>JSON mal formado o con un tipo equivocado (por ejemplo "acompanante": "si").</summary>
    public static IResult CuerpoIlegible(string? rutaJson)
    {
        var campo = rutaJson?.TrimStart('$').TrimStart('.');
        ErrorCampo[] campos = string.IsNullOrEmpty(campo)
            ? []
            : [new ErrorCampo(campo, "El valor no tiene el formato esperado.")];

        return Results.Json(
            new ErrorRespuesta("VALIDACION", "El cuerpo de la petición no es un JSON válido.", campos),
            statusCode: StatusCodes.Status400BadRequest);
    }

    public static Task EscribirAsync(HttpContext contexto, int estado, string codigo, string mensaje)
    {
        contexto.Response.StatusCode = estado;

        return contexto.Response.WriteAsJsonAsync(new ErrorRespuesta(codigo, mensaje, []));
    }
}