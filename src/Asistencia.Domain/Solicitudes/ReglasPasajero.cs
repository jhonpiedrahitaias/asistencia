using System.Text;
using System.Text.RegularExpressions;

namespace Asistencia.Domain.Solicitudes;

/// <summary>Reglas de los datos del pasajero. El formulario debe aplicar estas mismas.</summary>
public static partial class ReglasPasajero
{
    public const int NombreMaximo = 60;
    public const int ObservacionesMaximo = 200;

    // [0-9] y no \d (que admite dígitos de otros alfabetos); \z y no $ (que admite un salto de línea final).
    [GeneratedRegex(@"\A[\p{L}\p{M} '\-]+\z")]
    private static partial Regex PatronNombre();

    [GeneratedRegex(@"\A[0-9]{6,10}\z")]
    private static partial Regex PatronCedula();

    [GeneratedRegex(@"\A[0-9]{6,7}\z")]
    private static partial Regex PatronExtranjeria();

    [GeneratedRegex(@"\A[A-Z0-9]{6,9}\z")]
    private static partial Regex PatronPasaporte();

    /// <summary>
    /// Quita espacios de los extremos, cambia el apóstrofo tipográfico de las tabletas (’) por el recto
    /// y compone las tildes (forma NFC).
    /// </summary>
    public static string NormalizarNombre(string? valor)
    {
        var texto = (valor ?? string.Empty).Trim().Replace('’', '\'');
        if (texto.Length > NombreMaximo * 4)
        {
            return string.Empty; // Ni se normaliza: con texto hostil muy largo es costosísimo.
        }

        try
        {
            return texto.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return string.Empty; // Texto Unicode inválido: lo rechaza la validación.
        }
    }

    public static bool EsNombreValido(string normalizado) =>
        normalizado.Length is >= 1 and <= NombreMaximo
        && PatronNombre().IsMatch(normalizado)
        && normalizado.Any(char.IsLetter);

    public static bool EsDocumentoValido(TipoDocumento tipo, string numero) => tipo switch
    {
        TipoDocumento.CC => PatronCedula().IsMatch(numero),
        TipoDocumento.CE => PatronExtranjeria().IsMatch(numero),
        TipoDocumento.PA => PatronPasaporte().IsMatch(numero),
        _ => false
    };

    public static string ReglaDocumento(TipoDocumento tipo) => tipo switch
    {
        TipoDocumento.CC => "La cédula de ciudadanía tiene de 6 a 10 dígitos, sin puntos.",
        TipoDocumento.CE => "La cédula de extranjería tiene de 6 a 7 dígitos.",
        _ => "El pasaporte tiene de 6 a 9 letras mayúsculas o dígitos."
    };

    /// <summary>Deja visibles solo los 4 últimos caracteres: "CC ••••••4821".</summary>
    public static string EnmascararDocumento(TipoDocumento tipo, string numero)
    {
        var ocultos = Math.Max(0, numero.Length - 4);
        return $"{tipo} {new string('•', ocultos)}{numero[ocultos..]}";
    }
}