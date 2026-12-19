using Comedor.Application.DTOs;
using Comedor.Domain.Exceptions;

namespace Comedor.Application.Services;

internal static class EventoValidator
{
    public static void Validar(EventoRequest request)
    {
        if (request.Fecha == default)
            throw new ValidacionException("La fecha es obligatoria.");

        if (request.Fecha < new DateOnly(2000, 1, 1))
            throw new ValidacionException("La fecha no es válida.");

        if (request.Fecha > DateOnly.FromDateTime(DateTime.Today))
            throw new ValidacionException("La fecha no puede ser futura.");

        if (request.Raciones <= 0)
            throw new ValidacionException("Las raciones deben ser mayores a cero.");
    }
}
