using Comedor.Application.DTOs;
using Comedor.Application.Interfaces;
using Comedor.Domain.Exceptions;

namespace Comedor.Application.Services;

public sealed class SaldoService
{
    private readonly ISaldoQuery _saldos;

    public SaldoService(ISaldoQuery saldos)
    {
        _saldos = saldos;
    }

    public Task<IReadOnlyList<ServicioSaldoResponse>> ListarAsync(CancellationToken ct)
        => _saldos.ListarAsync(ct);

    public async Task<ServicioSaldoResponse> ObtenerAsync(long id, CancellationToken ct)
        => await _saldos.ObtenerAsync(id, ct)
           ?? throw new NoEncontradoException($"No existe el servicio {id}.");
}
