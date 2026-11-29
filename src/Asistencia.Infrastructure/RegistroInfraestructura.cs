using Asistencia.Application.Puertos;
using Asistencia.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Asistencia.Infrastructure;

/// <summary>
/// Único punto donde se elige la base de datos. Cambiarla es cambiar este proyecto (adaptador de salida).
/// </summary>
public static class RegistroInfraestructura
{
    public static IServiceCollection AddInfraestructura(
        this IServiceCollection servicios,
        Func<IServiceProvider, string> cadenaDeConexion)
    {
        servicios.AddDbContext<AsistenciaDbContext>((proveedor, opciones) =>
            opciones.UseSqlite(cadenaDeConexion(proveedor)));
        servicios.AddSingleton<TurnoDeEscritura>();
        servicios.AddScoped<IVueloRepositorio, VueloRepositorio>();
        servicios.AddScoped<ISolicitudRepositorio, SolicitudRepositorio>();

        return servicios;
    }

    /// <summary>Aplica las migraciones y siembra los datos de ejemplo si la base está vacía.</summary>
    public static async Task PrepararBaseDeDatosAsync(
        this IServiceProvider servicios,
        bool reiniciar,
        int solicitudesSinteticas)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<AsistenciaDbContext>();

        if (reiniciar)
        {
            await db.Database.EnsureDeletedAsync();
        }

        await db.Database.MigrateAsync();
        await Semilla.SembrarAsync(
            db, alcance.ServiceProvider.GetRequiredService<TimeProvider>(), solicitudesSinteticas);
    }
}