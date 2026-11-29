using Asistencia.Application.Comun;
using Asistencia.Application.Puertos;

namespace Asistencia.Application.Solicitudes;

public sealed class ConsultarSolicitudes(IVueloRepositorio vuelos, ISolicitudRepositorio solicitudes)
{
    public async Task<Resultado<ListaSolicitudes>> EjecutarAsync(
        Usuario usuario,
        string codigoVuelo,
        CancellationToken cancelacion)
    {
        var vuelo = await vuelos.BuscarPorCodigoAsync(codigoVuelo, cancelacion);
        if (vuelo is null)
        {
            return Fallo.VueloNoExiste;
        }

        if (!usuario.PuedeOperar(vuelo.Aerolinea))
        {
            return Fallo.SinPermiso;
        }

        var encontradas = await solicitudes.ListarPorVueloAsync(vuelo.Id, cancelacion);

        return new ListaSolicitudes(
            [.. encontradas.Select(solicitud => SolicitudSalida.Desde(solicitud, vuelo.Codigo))]);
    }
}