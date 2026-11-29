namespace Asistencia.Domain.Comun;

/// <summary>El aeropuerto opera en hora de Colombia (UTC-5, sin horario de verano).</summary>
public static class HoraColombia
{
    public static readonly TimeSpan Desfase = TimeSpan.FromHours(-5);

    public static DateTimeOffset Convertir(DateTimeOffset instante) => instante.ToOffset(Desfase);
}