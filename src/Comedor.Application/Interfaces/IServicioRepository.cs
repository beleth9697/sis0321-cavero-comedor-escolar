namespace Comedor.Application.Interfaces;

public interface IServicioRepository
{
    Task<long> CrearAsync(string nombre, int? reservaMinima, CancellationToken ct);
    Task<bool> ExisteAsync(long id, CancellationToken ct);
}
