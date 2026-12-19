using Comedor.Application.DTOs;
using Comedor.Application.Interfaces;
using Comedor.Domain.Exceptions;

namespace Comedor.Application.Services;

public sealed class ServicioService
{
    private readonly IServicioRepository _servicios;
    private readonly ISaldoQuery _saldos;

    public ServicioService(IServicioRepository servicios, ISaldoQuery saldos)
    {
        _servicios = servicios;
        _saldos = saldos;
    }

    public async Task<ServicioSaldoResponse> CrearAsync(ServicioRequest request, CancellationToken ct)
    {
        var nombre = request.Nombre?.Trim() ?? string.Empty;

        if (nombre.Length == 0)
            throw new ValidacionException("El nombre del servicio es obligatorio.");

        if (nombre.Length > 80)
            throw new ValidacionException("El nombre no puede superar los 80 caracteres.");

        if (request.ReservaMinima is < 0)
            throw new ValidacionException("La reserva mínima no puede ser negativa.");

        var id = await _servicios.CrearAsync(nombre, request.ReservaMinima, ct);

        return await _saldos.ObtenerAsync(id, ct)
            ?? throw new InvalidOperationException("No se pudo leer el saldo del servicio creado.");
    }
}
