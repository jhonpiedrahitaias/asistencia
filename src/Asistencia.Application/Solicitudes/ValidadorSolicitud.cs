using Asistencia.Application.Comun;
using Asistencia.Domain.Solicitudes;

namespace Asistencia.Application.Solicitudes;

/// <summary>Valida la entrada completa y acumula un error por campo, con la ruta del JSON.</summary>
public static class ValidadorSolicitud
{
    public static (DatosSolicitud? Datos, IReadOnlyList<ErrorCampo> Errores) Validar(SolicitudEntrada entrada)
    {
        var errores = new List<ErrorCampo>();
        var pasajero = entrada.Pasajero;

        var nombres = ReglasPasajero.NormalizarNombre(pasajero?.Nombres);
        if (!ReglasPasajero.EsNombreValido(nombres))
        {
            errores.Add(new("pasajero.nombres", "Usa de 1 a 60 letras, espacios, guion o apóstrofo."));
        }

        var apellidos = ReglasPasajero.NormalizarNombre(pasajero?.Apellidos);
        if (!ReglasPasajero.EsNombreValido(apellidos))
        {
            errores.Add(new("pasajero.apellidos", "Usa de 1 a 60 letras, espacios, guion o apóstrofo."));
        }

        var hayTipo = EsValorDe(pasajero?.TipoDocumento, out TipoDocumento tipo);
        if (!hayTipo)
        {
            errores.Add(new("pasajero.tipoDocumento", "Selecciona el tipo de documento: CC, CE o PA."));
        }

        var numero = pasajero?.NumeroDocumento ?? string.Empty;
        if (numero.Length == 0)
        {
            errores.Add(new("pasajero.numeroDocumento", "Escribe el número de documento."));
        }
        else if (hayTipo && !ReglasPasajero.EsDocumentoValido(tipo, numero))
        {
            errores.Add(new("pasajero.numeroDocumento", ReglasPasajero.ReglaDocumento(tipo)));
        }

        if (!EsValorDe(entrada.CodigoServicio, out CodigoServicio servicio))
        {
            errores.Add(new("codigoServicio", "Selecciona un código de servicio válido."));
        }

        if (entrada.Acompanante is null)
        {
            errores.Add(new("acompanante", "Indica si viaja con acompañante."));
        }

        // Las observaciones se guardan tal como se escribieron: no se recortan ni se alteran.
        var observaciones = entrada.Observaciones ?? string.Empty;
        if (observaciones.Length > ReglasPasajero.ObservacionesMaximo)
        {
            errores.Add(new("observaciones", "Las observaciones admiten hasta 200 caracteres."));
        }

        return errores.Count > 0
            ? (null, errores)
            : (new DatosSolicitud(nombres, apellidos, tipo, numero, servicio, entrada.Acompanante!.Value, observaciones),
                errores);
    }

    // Solo acepta el nombre exacto: Enum.TryParse por sí solo también aceptaría "0" o "1".
    private static bool EsValorDe<T>(string? valor, out T resultado)
        where T : struct, Enum
    {
        resultado = default;
        return valor is not null && Enum.GetNames<T>().Contains(valor) && Enum.TryParse(valor, out resultado);
    }
}