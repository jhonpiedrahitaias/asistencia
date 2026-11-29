using Asistencia.Domain.Vuelos;

namespace Asistencia.Domain.Solicitudes;

/// <summary>Datos de una solicitud ya validados y normalizados.</summary>
public sealed record DatosSolicitud(
    string Nombres,
    string Apellidos,
    TipoDocumento TipoDocumento,
    string NumeroDocumento,
    CodigoServicio Servicio,
    bool Acompanante,
    string Observaciones)
{
    // Un record imprime todas sus propiedades: así los datos personales no terminan en un registro.
    public override string ToString() => nameof(DatosSolicitud);
}

public sealed class SolicitudAsistencia
{
    private SolicitudAsistencia()
    {
    }

    public int Id { get; private set; }
    public int VueloId { get; private set; }
    public string Nombres { get; private set; } = string.Empty;
    public string Apellidos { get; private set; } = string.Empty;
    public TipoDocumento TipoDocumento { get; private set; }
    public string NumeroDocumento { get; private set; } = string.Empty;
    public CodigoServicio Servicio { get; private set; }
    public bool Acompanante { get; private set; }
    public string Observaciones { get; private set; } = string.Empty;
    public EstadoSolicitud Estado { get; private set; }
    public DateTimeOffset RegistradaEn { get; private set; }

    public string Codigo => $"SA-{Id}";

    public static SolicitudAsistencia Registrar(Vuelo vuelo, DatosSolicitud datos, DateTimeOffset ahora)
    {
        if (vuelo.EstaCerrado)
        {
            throw new InvalidOperationException("El vuelo ya salió.");
        }

        return new SolicitudAsistencia
        {
            VueloId = vuelo.Id,
            Nombres = datos.Nombres,
            Apellidos = datos.Apellidos,
            TipoDocumento = datos.TipoDocumento,
            NumeroDocumento = datos.NumeroDocumento,
            Servicio = datos.Servicio,
            Acompanante = datos.Acompanante,
            Observaciones = datos.Observaciones,
            Estado = PlazoNotificacion.Evaluar(vuelo.SalidaProgramada, ahora),
            RegistradaEn = ahora
        };
    }

    /// <summary>Indica si un reenvío trae exactamente lo mismo que ya está registrado.</summary>
    public bool TieneLosMismosDatos(DatosSolicitud datos) => datos == new DatosSolicitud(
        Nombres, Apellidos, TipoDocumento, NumeroDocumento, Servicio, Acompanante, Observaciones);
}