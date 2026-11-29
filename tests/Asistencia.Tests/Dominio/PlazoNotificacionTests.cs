using Asistencia.Domain.Solicitudes;

namespace Asistencia.Tests.Dominio;

public sealed class PlazoNotificacionTests
{
    private static readonly DateTimeOffset Salida = new(2026, 12, 10, 12, 0, 0, TimeSpan.FromHours(-5));

    [Theory]
    [InlineData(60 * 3600, EstadoSolicitud.Confirmada)]
    [InlineData(48 * 3600, EstadoSolicitud.Confirmada)]        // exactamente 48 h
    [InlineData(48 * 3600 - 1, EstadoSolicitud.MejorEsfuerzo)] // un segundo tarde
    [InlineData(20 * 3600, EstadoSolicitud.MejorEsfuerzo)]
    [InlineData(-3600, EstadoSolicitud.MejorEsfuerzo)]         // la hora programada ya pasó
    public void El_estado_depende_de_la_anticipacion(int segundosDeAnticipacion, EstadoSolicitud esperado)
    {
        var estado = PlazoNotificacion.Evaluar(Salida, Salida.AddSeconds(-segundosDeAnticipacion));

        Assert.Equal(esperado, estado);
    }

    [Fact]
    public void Compara_instantes_aunque_las_zonas_horarias_sean_distintas()
    {
        var ahoraEnUtc = Salida.AddHours(-48).ToUniversalTime();

        Assert.Equal(EstadoSolicitud.Confirmada, PlazoNotificacion.Evaluar(Salida, ahoraEnUtc));
    }
}