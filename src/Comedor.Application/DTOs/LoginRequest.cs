namespace Comedor.Application.DTOs;

public sealed record LoginRequest(string NombreUsuario, string Contrasena, bool Recordarme = false);
