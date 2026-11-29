namespace Asistencia.Domain.Vuelos;

public enum EstadoVuelo
{
    Programado,
    Demorado,
    Salio
}

public sealed class Vuelo
{
    private Vuelo()
    {
    }

    public Vuelo(
        string codigo,
        string aerolinea,
        string destino,
        DateTimeOffset salidaProgramada,
        DateTimeOffset? salidaEstimada,
        EstadoVuelo estado)
    {
        Codigo = codigo;
        Aerolinea = aerolinea;
        Destino = destino;
        SalidaProgramada = salidaProgramada;
        SalidaEstimada = salidaEstimada;
        Estado = estado;
    }

    public int Id { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Aerolinea { get; private set; } = string.Empty;
    public string Destino { get; private set; } = string.Empty;

    /// <summary>STD: hora programada de salida.</summary>
    public DateTimeOffset SalidaProgramada { get; private set; }

    /// <summary>ETD: hora estimada, solo cuando el vuelo está demorado.</summary>
    public DateTimeOffset? SalidaEstimada { get; private set; }

    public EstadoVuelo Estado { get; private set; }

    /// <summary>Un vuelo que ya salió no admite solicitudes.</summary>
    public bool EstaCerrado => Estado == EstadoVuelo.Salio;

    public void MarcarSalida() => Estado = EstadoVuelo.Salio;
}