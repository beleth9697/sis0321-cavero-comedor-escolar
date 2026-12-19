using Comedor.Application.DTOs;
using Comedor.Application.Interfaces;
using Comedor.Domain.Exceptions;

namespace Comedor.Application.Services;

public sealed class EntregaService
{
    private readonly IEntregaUnitOfWork _unitOfWork;

    public EntregaService(IEntregaUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<CreadoResponse> RegistrarAsync(long servicioId, EventoRequest request, CancellationToken ct)
    {
        EventoValidator.Validar(request);

        await _unitOfWork.BeginAsync(ct);

        try
        {
            var disponibles = await _unitOfWork.BloquearYCalcularDisponiblesAsync(servicioId, ct);

            // RN-02: la entrega se rechaza si supera lo disponible.
            // La igualdad SÍ se permite (a diferencia de la alerta, que es estricta).
            if (request.Raciones > disponibles)
                throw new SaldoInsuficienteException(disponibles, request.Raciones);

            var id = await _unitOfWork.InsertarEntregaAsync(servicioId, request.Fecha, request.Raciones, ct);
            await _unitOfWork.CommitAsync(ct);
            return new CreadoResponse(id);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }
}
