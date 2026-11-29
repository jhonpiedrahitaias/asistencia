namespace Asistencia.Application.Comun;

public enum Rol
{
    AgenteAerolinea,
    Coordinador
}

/// <summary>Quién hace la operación. La aplicación no sabe de HTTP ni de tokens.</summary>
public sealed record Usuario(string Nombre, Rol Rol, string? Aerolinea)
{
    /// <summary>El coordinador consulta, pero no registra.</summary>
    public bool PuedeRegistrar => Rol == Rol.AgenteAerolinea;

    /// <summary>El agente solo opera vuelos de su aerolínea; el coordinador consulta todos.</summary>
    public bool PuedeOperar(string aerolinea) =>
        Rol == Rol.Coordinador || string.Equals(Aerolinea, aerolinea, StringComparison.Ordinal);
}