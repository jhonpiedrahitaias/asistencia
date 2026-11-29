using Microsoft.AspNetCore.Diagnostics;

namespace Asistencia.Api.Errores;

public sealed class ManejadorExcepciones(ILogger<ManejadorExcepciones> registro) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception error, CancellationToken cancelacion)
    {
        // Error del cliente que detecta el servidor, como un cuerpo demasiado grande.
        if (error is BadHttpRequestException peticion)
        {
            registro.LogWarning("Petición rechazada con estado {Estado}", peticion.StatusCode);
            await RespuestasError.EscribirAsync(
                contexto, peticion.StatusCode, "VALIDACION", "La petición no es válida.");
            return true;
        }

        // Solo el tipo y la traza: el mensaje de una excepción podría traer datos del pasajero.
        registro.LogError("Error no controlado {Tipo}\n{Traza}", error.GetType().FullName, error.StackTrace);

        await RespuestasError.EscribirAsync(
            contexto, StatusCodes.Status500InternalServerError, "ERROR_INTERNO",
            "No pudimos atender la petición. Inténtalo de nuevo.");

        return true;
    }
}