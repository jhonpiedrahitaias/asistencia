using System.Globalization;
using Asistencia.Domain.Comun;
using Asistencia.Domain.Solicitudes;
using Asistencia.Domain.Vuelos;
using Microsoft.EntityFrameworkCore;

namespace Asistencia.Infrastructure.Persistencia;

/// <summary>Datos de la sección 4.1: las horas son relativas al momento de sembrar (T), en hora de Colombia.</summary>
internal static class Semilla
{
    public static async Task SembrarAsync(AsistenciaDbContext db, TimeProvider reloj, int solicitudesSinteticas)
    {
        if (await db.Vuelos.AnyAsync())
        {
            return;
        }

        var ahora = reloj.GetUtcNow();
        var t = HoraColombia.Convertir(ahora);

        var charter = new Vuelo("AN8120", "AN", "Lima (LIM)", t.AddHours(60), null, EstadoVuelo.Programado);
        db.Vuelos.AddRange(
            charter,
            new Vuelo("AN4512", "AN", "Bogotá (BOG)", t.AddHours(20), null, EstadoVuelo.Programado),
            new Vuelo("AN4518", "AN", "Cartagena (CTG)", t.AddHours(47), t.AddHours(50), EstadoVuelo.Demorado),
            new Vuelo("AN4501", "AN", "Medellín (MDE)", t.AddHours(-2), null, EstadoVuelo.Salio),
            new Vuelo("VP2207", "VP", "Panamá (PTY)", t.AddHours(72), null, EstadoVuelo.Programado));
        await db.SaveChangesAsync();

        // Solicitudes sintéticas del chárter para medir el rendimiento. No son datos reales.
        db.Solicitudes.AddRange(Enumerable.Range(1, solicitudesSinteticas)
            .Select(i => SolicitudAsistencia.Registrar(charter, Sintetica(i), ahora)));
        await db.SaveChangesAsync();
    }

    private static DatosSolicitud Sintetica(int i)
    {
        string[] nombres = ["María José", "Liam", "Rosa Elena", "Andrés Felipe", "Sofía"];
        string[] apellidos = ["Ñañez Ortiz", "O'Connor", "Gómez-Patiño", "Rodríguez Ríos"];
        var servicios = Enum.GetValues<CodigoServicio>();

        return new DatosSolicitud(
            nombres[i % nombres.Length],
            apellidos[i % apellidos.Length],
            TipoDocumento.CC,
            (1_000_000_000L + i).ToString(CultureInfo.InvariantCulture),
            servicios[i % servicios.Length],
            i % 2 == 0,
            $"Solicitud sintética {i} de la delegación deportiva.");
    }
}