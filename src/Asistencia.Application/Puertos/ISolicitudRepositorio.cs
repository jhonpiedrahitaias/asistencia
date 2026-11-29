using Asistencia.Domain.Solicitudes;

namespace Asistencia.Application.Puertos;

/// <summary>Puerto de salida: dónde se guardan las solicitudes.</summary>
public interface ISolicitudRepositorio
{
    Task<SolicitudAsistencia?> BuscarAsync(
        int vueloId,
        TipoDocumento tipoDocumento,
        string numeroDocumento,
        CodigoServicio servicio,
        CancellationToken cancelacion);

    /// <summary>
    /// Devuelve false si ya existe una solicitud con la misma clave (vuelo, documento y servicio),
    /// también cuando otra petición la guardó al mismo tiempo.
    /// </summary>
    Task<bool> IntentarAgregarAsync(SolicitudAsistencia solicitud, CancellationToken cancelacion);

    Task<IReadOnlyList<SolicitudAsistencia>> ListarPorVueloAsync(int vueloId, CancellationToken cancelacion);
}