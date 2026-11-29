using Asistencia.Application.Comun;
using Asistencia.Application.Puertos;
using Asistencia.Domain.Solicitudes;
using Asistencia.Domain.Vuelos;

namespace Asistencia.Application.Solicitudes;

/// <summary>
/// Caso de uso de registro. Orden: permiso, vuelo, aerolínea, datos, reenvío, vuelo cerrado, guardar.
/// Cualquier canal (esta API o la futura mensajería) pasa por las mismas reglas.
/// </summary>
public sealed class RegistrarSolicitud(
    IVueloRepositorio vuelos,
    ISolicitudRepositorio solicitudes,
    TimeProvider reloj)
{
    public async Task<Resultado<SolicitudSalida>> EjecutarAsync(
        Usuario usuario,
        string codigoVuelo,
        SolicitudEntrada entrada,
        CancellationToken cancelacion)
    {
        if (!usuario.PuedeRegistrar)
        {
            return Fallo.SinPermiso;
        }

        var vuelo = await vuelos.BuscarPorCodigoAsync(codigoVuelo, cancelacion);
        if (vuelo is null)
        {
            return Fallo.VueloNoExiste;
        }

        if (!usuario.PuedeOperar(vuelo.Aerolinea))
        {
            return Fallo.SinPermiso;
        }

        var (datos, errores) = ValidadorSolicitud.Validar(entrada);
        if (datos is null)
        {
            return Fallo.Validacion(errores);
        }

        // Un reenvío se reconoce antes de revisar si el vuelo salió: lo ya registrado sigue registrado.
        var existente = await BuscarAsync(vuelo, datos, cancelacion);
        if (existente is not null)
        {
            return ResponderReenvio(existente, datos, vuelo);
        }

        if (vuelo.EstaCerrado)
        {
            return Fallo.VueloCerrado;
        }

        var solicitud = SolicitudAsistencia.Registrar(vuelo, datos, reloj.GetUtcNow());
        if (await solicitudes.IntentarAgregarAsync(solicitud, cancelacion))
        {
            return SolicitudSalida.Desde(solicitud, vuelo.Codigo);
        }

        // Otra petición igual ganó la carrera entre la búsqueda y el guardado.
        existente = await BuscarAsync(vuelo, datos, cancelacion)
            ?? throw new InvalidOperationException("No fue posible registrar la solicitud.");

        return ResponderReenvio(existente, datos, vuelo);
    }

    private Task<SolicitudAsistencia?> BuscarAsync(Vuelo vuelo, DatosSolicitud datos, CancellationToken cancelacion) =>
        solicitudes.BuscarAsync(
            vuelo.Id, datos.TipoDocumento, datos.NumeroDocumento, datos.Servicio, cancelacion);

    // Igual a lo registrado: se devuelve la original. Distinto: se avisa, sin perder datos en silencio.
    private static Resultado<SolicitudSalida> ResponderReenvio(
        SolicitudAsistencia existente,
        DatosSolicitud datos,
        Vuelo vuelo) =>
        existente.TieneLosMismosDatos(datos)
            ? SolicitudSalida.Desde(existente, vuelo.Codigo)
            : Fallo.SolicitudDuplicada;
}