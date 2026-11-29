using Asistencia.Domain.Comun;
using Asistencia.Domain.Solicitudes;

namespace Asistencia.Application.Solicitudes;

// Entrada: todo es opcional para poder responder con un error por cada campo que falte.
public sealed record PasajeroEntrada(string? Nombres, string? Apellidos, string? TipoDocumento, string? NumeroDocumento)
{
    public override string ToString() => nameof(PasajeroEntrada);
}

public sealed record SolicitudEntrada(
    PasajeroEntrada? Pasajero,
    string? CodigoServicio,
    bool? Acompanante,
    string? Observaciones)
{
    public override string ToString() => nameof(SolicitudEntrada);
}

// Salida: la forma exacta del contrato. El documento completo nunca sale.
public sealed record PasajeroSalida(string NombreCompleto, string DocumentoEnmascarado)
{
    public override string ToString() => nameof(PasajeroSalida);
}

public sealed record SolicitudSalida(
    string Id,
    string CodigoVuelo,
    string Estado,
    DateTimeOffset RegistradaEn,
    PasajeroSalida Pasajero,
    string CodigoServicio,
    bool Acompanante,
    string Observaciones)
{
    public override string ToString() => Id;

    public static SolicitudSalida Desde(SolicitudAsistencia solicitud, string codigoVuelo) => new(
        solicitud.Codigo,
        codigoVuelo,
        solicitud.Estado == EstadoSolicitud.Confirmada ? "CONFIRMADA" : "MEJOR_ESFUERZO",
        HoraColombia.Convertir(solicitud.RegistradaEn),
        new PasajeroSalida(
            $"{solicitud.Nombres} {solicitud.Apellidos}",
            ReglasPasajero.EnmascararDocumento(solicitud.TipoDocumento, solicitud.NumeroDocumento)),
        solicitud.Servicio.ToString(),
        solicitud.Acompanante,
        solicitud.Observaciones);
}

public sealed record ListaSolicitudes(IReadOnlyList<SolicitudSalida> Elementos);