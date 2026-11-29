using Asistencia.Domain.Vuelos;

namespace Asistencia.Application.Puertos;

/// <summary>Puerto de salida: de dónde vienen los vuelos.</summary>
public interface IVueloRepositorio
{
    Task<Vuelo?> BuscarPorCodigoAsync(string codigo, CancellationToken cancelacion);
}