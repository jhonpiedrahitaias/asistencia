namespace Asistencia.Application.Comun;

public enum TipoFallo
{
    Validacion,
    SinPermiso,
    VueloNoExiste,
    VueloCerrado,
    SolicitudDuplicada
}

public sealed record ErrorCampo(string Campo, string Mensaje);

/// <summary>Fallo de negocio. El adaptador HTTP decide el código de estado.</summary>
public sealed record Fallo(TipoFallo Tipo, string Mensaje, IReadOnlyList<ErrorCampo> Campos)
{
    public static readonly Fallo SinPermiso =
        new(TipoFallo.SinPermiso, "No tienes permiso para esta operación.", []);

    public static readonly Fallo VueloNoExiste =
        new(TipoFallo.VueloNoExiste, "El vuelo no existe.", []);

    public static readonly Fallo VueloCerrado =
        new(TipoFallo.VueloCerrado, "El vuelo ya salió y no admite solicitudes.", []);

    public static readonly Fallo SolicitudDuplicada = new(
        TipoFallo.SolicitudDuplicada,
        "Ya hay una solicitud de este servicio para este pasajero en el vuelo, con datos distintos.",
        []);

    public static Fallo Validacion(IReadOnlyList<ErrorCampo> campos) =>
        new(TipoFallo.Validacion, "Revisa los campos marcados.", campos);
}

/// <summary>Un valor o un fallo: los errores de negocio no se manejan con excepciones.</summary>
public sealed class Resultado<T>
    where T : class
{
    private Resultado(T? valor, Fallo? fallo)
    {
        Valor = valor;
        Fallo = fallo;
    }

    public T? Valor { get; }
    public Fallo? Fallo { get; }

    public static implicit operator Resultado<T>(T valor) => new(valor, null);

    public static implicit operator Resultado<T>(Fallo fallo) => new(null, fallo);
}