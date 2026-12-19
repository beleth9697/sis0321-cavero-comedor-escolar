using Comedor.Application.DTOs;
using Comedor.Application.Interfaces;
using Comedor.Domain.Exceptions;

namespace Comedor.Application.Services;

public sealed class ProduccionService
{
    private readonly IServicioRepository _servicios;
    private readonly IProduccionRepository _producciones;

    public ProduccionService(IServicioRepository servicios, IProduccionRepository producciones)
    {
        _servicios = servicios;
        _producciones = producciones;
    }

    public async Task<CreadoResponse> RegistrarAsync(long servicioId, EventoRequest request, CancellationToken ct)
    {
        EventoValidator.Validar(request);

        if (!await _servicios.ExisteAsync(servicioId, ct))
            throw new NoEncontradoException($"No existe el servicio {servicioId}.");

        var id = await _producciones.CrearAsync(servicioId, request.Fecha, request.Raciones, ct);
        return new CreadoResponse(id);
    }
}
