using Asistencia.Domain.Solicitudes;
using Asistencia.Domain.Vuelos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Asistencia.Infrastructure.Persistencia;

public sealed class AsistenciaDbContext(DbContextOptions<AsistenciaDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Vuelo> Vuelos => Set<Vuelo>();
    public DbSet<SolicitudAsistencia> Solicitudes => Set<SolicitudAsistencia>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuracion)
    {
        // SQLite no ordena ni compara DateTimeOffset: cada instante se guarda en UTC como número.
        configuracion.Properties<DateTimeOffset>().HaveConversion<InstanteUtcConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelo) =>
        modelo.ApplyConfigurationsFromAssembly(typeof(AsistenciaDbContext).Assembly);
}

internal sealed class InstanteUtcConverter()
    : ValueConverter<DateTimeOffset, long>(
        instante => instante.UtcTicks,
        ticks => new DateTimeOffset(ticks, TimeSpan.Zero));