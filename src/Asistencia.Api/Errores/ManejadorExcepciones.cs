using Microsoft.AspNetCore.Diagnostics;

namespace Asistencia.Api.Errores;

public sealed class ManejadorExcepciones(ILogger<ManejadorExcepciones> registro) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception error, CancellationToken cancelacion)
    {
        // Solo el tipo y la traza: el mensaje de una excepción podría traer datos del pasajero.
        registro.LogError("Error no controlado {Tipo}\n{Traza}", error.GetType().FullName, error.StackTrace);

        var estado = error is BadHttpRequestException peticion
            ? peticion.StatusCode
            : StatusCodes.Status500InternalServerError;

        await RespuestasError.EscribirAsync(
            contexto, estado, "ERROR_INTERNO", "No pudimos atender la petición. Inténtalo de nuevo.");

        return true;
    }
}