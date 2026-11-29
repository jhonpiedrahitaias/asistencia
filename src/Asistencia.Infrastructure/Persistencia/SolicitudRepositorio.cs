using Asistencia.Application.Puertos;
using Asistencia.Domain.Solicitudes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Asistencia.Infrastructure.Persistencia;

internal sealed class SolicitudRepositorio(AsistenciaDbContext db, TurnoDeEscritura turno)
    : ISolicitudRepositorio
{
    private const int ViolacionDeUnicidad = 2067; // SQLITE_CONSTRAINT_UNIQUE

    public Task<SolicitudAsistencia?> BuscarAsync(
        int vueloId,
        TipoDocumento tipoDocumento,
        string numeroDocumento,
        CodigoServicio servicio,
        CancellationToken cancelacion) =>
        db.Solicitudes.AsNoTracking().SingleOrDefaultAsync(
            s => s.VueloId == vueloId
                && s.TipoDocumento == tipoDocumento
                && s.NumeroDocumento == numeroDocumento
                && s.Servicio == servicio,
            cancelacion);

    public async Task<bool> IntentarAgregarAsync(SolicitudAsistencia solicitud, CancellationToken cancelacion)
    {
        db.Solicitudes.Add(solicitud);
        await turno.Semaforo.WaitAsync(cancelacion);
        try
        {
            await db.SaveChangesAsync(cancelacion);
            return true;
        }
        catch (DbUpdateException error)
            when (error.InnerException is SqliteException { SqliteExtendedErrorCode: ViolacionDeUnicidad })
        {
            db.Entry(solicitud).State = EntityState.Detached;
            return false;
        }
        finally
        {
            turno.Semaforo.Release();
        }
    }

    public async Task<IReadOnlyList<SolicitudAsistencia>> ListarPorVueloAsync(
        int vueloId,
        CancellationToken cancelacion) =>
        await db.Solicitudes.AsNoTracking()
            .Where(s => s.VueloId == vueloId)
            .OrderByDescending(s => s.Id) // Lo más reciente primero
            .ToListAsync(cancelacion);
}