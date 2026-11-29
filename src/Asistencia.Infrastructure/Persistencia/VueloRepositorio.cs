using Asistencia.Application.Puertos;
using Asistencia.Domain.Vuelos;
using Microsoft.EntityFrameworkCore;

namespace Asistencia.Infrastructure.Persistencia;

internal sealed class VueloRepositorio(AsistenciaDbContext db) : IVueloRepositorio
{
    public Task<Vuelo?> BuscarPorCodigoAsync(string codigo, CancellationToken cancelacion)
    {
        var normalizado = codigo.Trim().ToUpperInvariant();

        return db.Vuelos.AsNoTracking()
            .SingleOrDefaultAsync(vuelo => vuelo.Codigo == normalizado, cancelacion);
    }
}