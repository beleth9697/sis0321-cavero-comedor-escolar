using Comedor.Domain;

namespace Comedor.Application.Interfaces;

/// <summary>
/// Credencial leída para autenticar. El hash nunca sale de la capa de persistencia
/// hacia la API; solo lo consume el servicio de usuarios.
/// </summary>
public sealed record CredencialUsuario(
    long Id,
    string NombreUsuario,
    string NombreCompleto,
    string Rol,
    bool Activo,
    string HashContrasena);

public interface IUsuarioRepository
{
    Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct);
    Task<Usuario?> ObtenerAsync(long id, CancellationToken ct);
    Task<CredencialUsuario?> ObtenerCredencialAsync(string nombreUsuario, CancellationToken ct);
    Task<long> CrearAsync(string nombreUsuario, string nombreCompleto, string hashContrasena, string rol, CancellationToken ct);
    Task<bool> ActualizarAsync(long id, string nombreUsuario, string nombreCompleto, string? hashContrasena, string rol, bool activo, CancellationToken ct);
    Task<bool> EliminarAsync(long id, CancellationToken ct);
    Task<int> ContarAdministradoresActivosAsync(CancellationToken ct);
    Task<bool> ExisteAlgunoAsync(CancellationToken ct);
}
