using Asistencia.Domain.Solicitudes;

namespace Asistencia.Tests.Dominio;

public sealed class ReglasPasajeroTests
{
    [Theory]
    [InlineData(TipoDocumento.CC, "1036654821", "CC ••••••4821")]
    [InlineData(TipoDocumento.CE, "482193", "CE ••2193")]
    [InlineData(TipoDocumento.PA, "XK4827731", "PA •••••7731")]
    public void El_documento_solo_muestra_los_4_ultimos_caracteres(TipoDocumento tipo, string numero, string esperado)
    {
        Assert.Equal(esperado, ReglasPasajero.EnmascararDocumento(tipo, numero));
    }

    [Theory]
    [InlineData("  O’Connor ", "O'Connor")]  // apóstrofo tipográfico y espacios
    [InlineData("José", "José")] // tilde descompuesta
    public void Los_nombres_se_normalizan(string escrito, string guardado)
    {
        var normalizado = ReglasPasajero.NormalizarNombre(escrito);

        Assert.Equal(guardado, normalizado);
        Assert.True(ReglasPasajero.EsNombreValido(normalizado));
    }

    [Fact]
    public void Los_datos_de_una_solicitud_no_se_imprimen()
    {
        var datos = new DatosSolicitud(
            "Liam", "O'Connor", TipoDocumento.PA, "XK4827731", CodigoServicio.BLND, false, "Nota");

        Assert.DoesNotContain("XK4827731", datos.ToString());
    }
}