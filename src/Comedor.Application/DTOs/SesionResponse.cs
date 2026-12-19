namespace Comedor.Application.DTOs;

public sealed record SesionResponse(long Id, string NombreUsuario, string NombreCompleto, string Rol);
