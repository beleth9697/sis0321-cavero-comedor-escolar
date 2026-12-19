using Comedor.Application.DTOs;

namespace Comedor.Application.Interfaces;

public interface ISaldoQuery
{
    Task<IReadOnlyList<ServicioSaldoResponse>> ListarAsync(CancellationToken ct);
    Task<ServicioSaldoResponse?> ObtenerAsync(long id, CancellationToken ct);
}
