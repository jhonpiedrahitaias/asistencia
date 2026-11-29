namespace Asistencia.Domain.Solicitudes;

/// <summary>Regla de las 48 horas. Una notificación tardía nunca se rechaza.</summary>
public static class PlazoNotificacion
{
    public static readonly TimeSpan Anticipacion = TimeSpan.FromHours(48);

    /// <summary>
    /// Se mide contra la salida PROGRAMADA (STD): es el horario publicado y no cambia con una demora.
    /// Exactamente 48 horas está dentro del plazo ("al menos 48 horas").
    /// </summary>
    public static EstadoSolicitud Evaluar(DateTimeOffset salidaProgramada, DateTimeOffset notificadaEn) =>
        salidaProgramada - notificadaEn >= Anticipacion
            ? EstadoSolicitud.Confirmada
            : EstadoSolicitud.MejorEsfuerzo;
}