namespace Comedor.Application.DTOs;

public sealed record CrearUsuarioRequest(
    string NombreUsuario,
    string NombreCompleto,
    string Contrasena,
    string Rol);
