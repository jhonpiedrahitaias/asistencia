using Asistencia.Domain.Solicitudes;
using Asistencia.Domain.Vuelos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Asistencia.Infrastructure.Persistencia;

internal sealed class VueloConfiguracion : IEntityTypeConfiguration<Vuelo>
{
    public void Configure(EntityTypeBuilder<Vuelo> vuelo)
    {
        vuelo.ToTable("vuelos");
        vuelo.HasKey(v => v.Id);
        vuelo.Property(v => v.Codigo).HasMaxLength(10).IsRequired();
        vuelo.HasIndex(v => v.Codigo).IsUnique();
        vuelo.Property(v => v.Aerolinea).HasMaxLength(2).IsRequired();
        vuelo.Property(v => v.Destino).HasMaxLength(60).IsRequired();
        vuelo.Property(v => v.Estado).HasConversion<string>().HasMaxLength(20);
    }
}

internal sealed class SolicitudConfiguracion : IEntityTypeConfiguration<SolicitudAsistencia>
{
    public void Configure(EntityTypeBuilder<SolicitudAsistencia> solicitud)
    {
        solicitud.ToTable("solicitudes_asistencia");
        solicitud.HasKey(s => s.Id);
        solicitud.HasOne<Vuelo>().WithMany().HasForeignKey(s => s.VueloId).OnDelete(DeleteBehavior.Restrict);
        solicitud.Property(s => s.Nombres).HasMaxLength(ReglasPasajero.NombreMaximo).IsRequired();
        solicitud.Property(s => s.Apellidos).HasMaxLength(ReglasPasajero.NombreMaximo).IsRequired();
        solicitud.Property(s => s.TipoDocumento).HasConversion<string>().HasMaxLength(2);
        solicitud.Property(s => s.NumeroDocumento).HasMaxLength(10).IsRequired();
        solicitud.Property(s => s.Servicio).HasConversion<string>().HasMaxLength(4);
        solicitud.Property(s => s.Estado).HasConversion<string>().HasMaxLength(20);
        solicitud.Property(s => s.Observaciones).HasMaxLength(ReglasPasajero.ObservacionesMaximo).IsRequired();

        // Contra duplicados decide la base de datos, también con dos peticiones al mismo tiempo.
        // Como empieza por VueloId, este índice sirve además para listar las solicitudes del vuelo.
        solicitud
            .HasIndex(s => new { s.VueloId, s.TipoDocumento, s.NumeroDocumento, s.Servicio })
            .IsUnique();
    }
}