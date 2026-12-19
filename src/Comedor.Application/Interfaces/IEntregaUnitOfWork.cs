namespace Comedor.Application.Interfaces;

/// <summary>
/// Unidad de trabajo para la entrega: mantiene una transacción y bloquea
/// la fila del servicio para que dos entregas concurrentes no dejen el saldo negativo.
/// </summary>
public interface IEntregaUnitOfWork
{
    Task BeginAsync(CancellationToken ct);
    Task<int> BloquearYCalcularDisponiblesAsync(long servicioId, CancellationToken ct);
    Task<long> InsertarEntregaAsync(long servicioId, DateOnly fecha, int raciones, CancellationToken ct);
    Task CommitAsync(CancellationToken ct);
    Task RollbackAsync(CancellationToken ct);
}
