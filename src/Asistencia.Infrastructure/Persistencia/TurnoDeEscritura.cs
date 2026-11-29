namespace Asistencia.Infrastructure.Persistencia;

/// <summary>
/// SQLite admite un solo escritor a la vez. Sin este turno, las escrituras simultáneas chocan y el
/// proveedor reintenta con pausas, lo que dispara el tiempo de respuesta. Con él esperan en fila.
/// Vale para una sola instancia de la API; con otro motor de base de datos esta clase desaparece.
/// </summary>
internal sealed class TurnoDeEscritura : IDisposable
{
    public SemaphoreSlim Semaforo { get; } = new(1, 1);

    public void Dispose() => Semaforo.Dispose();
}