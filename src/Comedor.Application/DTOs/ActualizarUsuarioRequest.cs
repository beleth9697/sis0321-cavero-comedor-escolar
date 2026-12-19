namespace Comedor.Application.DTOs;

public sealed record ActualizarUsuarioRequest(
    string NombreUsuario,
    string NombreCompleto,
    string? Contrasena,
    string Rol,
    bool Activo);
