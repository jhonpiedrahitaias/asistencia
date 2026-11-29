namespace Asistencia.Domain.Solicitudes;

public enum TipoDocumento
{
    CC, // Cédula de ciudadanía
    CE, // Cédula de extranjería
    PA  // Pasaporte
}

/// <summary>Códigos de servicio IATA.</summary>
public enum CodigoServicio
{
    WCHR, // No puede caminar distancias largas
    WCHS, // No puede usar escaleras
    WCHC, // Inmovilidad total
    BLND, // Persona ciega o con baja visión
    DEAF, // Persona sorda o con baja audición
    DPNA  // Discapacidad intelectual o del desarrollo
}

public enum EstadoSolicitud
{
    Confirmada,   // Notificada dentro del plazo: el operador garantiza el servicio
    MejorEsfuerzo // Notificada fuera del plazo: se registra igual
}