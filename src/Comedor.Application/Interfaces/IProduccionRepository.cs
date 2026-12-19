namespace Comedor.Application.Interfaces;

public interface IProduccionRepository
{
    Task<long> CrearAsync(long servicioId, DateOnly fecha, int raciones, CancellationToken ct);
}
