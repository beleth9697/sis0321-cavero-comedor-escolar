using Comedor.Application.DTOs;
using Comedor.Application.Interfaces;
using Comedor.Domain;
using Comedor.Domain.Exceptions;

namespace Comedor.Application.Services;

public sealed class UsuarioService
{
    private const int LongitudMinimaContrasena = 8;
    private const int LongitudMaximaContrasena = 128;

    private readonly IUsuarioRepository _usuarios;
    private readonly IPasswordHasher _hasher;

    public UsuarioService(IUsuarioRepository usuarios, IPasswordHasher hasher)
    {
        _usuarios = usuarios;
        _hasher = hasher;
    }

    public async Task<SesionResponse> AutenticarAsync(LoginRequest request, CancellationToken ct)
    {
        var nombreUsuario = NormalizarNombreUsuario(request.NombreUsuario);

        if (nombreUsuario.Length == 0 || string.IsNullOrEmpty(request.Contrasena))
            throw new NoAutorizadoException("Usuario o contraseña incorrectos.");

        var credencial = await _usuarios.ObtenerCredencialAsync(nombreUsuario, ct);

        // El mismo mensaje evita revelar si el usuario existe o está inactivo.
        if (credencial is null
            || !credencial.Activo
            || !_hasher.Verificar(request.Contrasena, credencial.HashContrasena))
        {
            throw new NoAutorizadoException("Usuario o contraseña incorrectos.");
        }

        return new SesionResponse(
            credencial.Id,
            credencial.NombreUsuario,
            credencial.NombreCompleto,
            credencial.Rol);
    }

    public async Task<IReadOnlyList<UsuarioResponse>> ListarAsync(CancellationToken ct)
    {
        var usuarios = await _usuarios.ListarAsync(ct);
        return usuarios.Select(Mapear).ToList();
    }

    public async Task<UsuarioResponse> ObtenerAsync(long id, CancellationToken ct)
    {
        var usuario = await _usuarios.ObtenerAsync(id, ct)
            ?? throw new NoEncontradoException($"No existe el usuario {id}.");

        return Mapear(usuario);
    }

    public async Task<UsuarioResponse> CrearAsync(CrearUsuarioRequest request, CancellationToken ct)
    {
        var nombreUsuario = ValidarNombreUsuario(request.NombreUsuario);
        var nombreCompleto = ValidarNombreCompleto(request.NombreCompleto);
        var rol = ValidarRol(request.Rol);
        var contrasena = ValidarContrasena(request.Contrasena, obligatoria: true);

        var id = await _usuarios.CrearAsync(
            nombreUsuario,
            nombreCompleto,
            _hasher.Hash(contrasena),
            rol,
            ct);

        return await ObtenerAsync(id, ct);
    }

    public async Task<UsuarioResponse> ActualizarAsync(long id, ActualizarUsuarioRequest request, CancellationToken ct)
    {
        var actual = await _usuarios.ObtenerAsync(id, ct)
            ?? throw new NoEncontradoException($"No existe el usuario {id}.");

        var nombreUsuario = ValidarNombreUsuario(request.NombreUsuario);
        var nombreCompleto = ValidarNombreCompleto(request.NombreCompleto);
        var rol = ValidarRol(request.Rol);
        var contrasena = ValidarContrasena(request.Contrasena, obligatoria: false);
        var hash = contrasena.Length == 0 ? null : _hasher.Hash(contrasena);

        await VerificarUltimoAdministradorAsync(actual, rol, request.Activo, ct);

        var actualizado = await _usuarios.ActualizarAsync(
            id,
            nombreUsuario,
            nombreCompleto,
            hash,
            rol,
            request.Activo,
            ct);

        if (!actualizado)
            throw new NoEncontradoException($"No existe el usuario {id}.");

        return await ObtenerAsync(id, ct);
    }

    public async Task EliminarAsync(long id, CancellationToken ct)
    {
        var actual = await _usuarios.ObtenerAsync(id, ct)
            ?? throw new NoEncontradoException($"No existe el usuario {id}.");

        if (actual.Rol == Roles.Administrador
            && actual.Activo
            && await _usuarios.ContarAdministradoresActivosAsync(ct) <= 1)
        {
            throw new ConflictoException("Debe existir al menos un administrador activo.");
        }

        if (!await _usuarios.EliminarAsync(id, ct))
            throw new NoEncontradoException($"No existe el usuario {id}.");
    }

    private async Task VerificarUltimoAdministradorAsync(
        Usuario actual,
        string nuevoRol,
        bool nuevoActivo,
        CancellationToken ct)
    {
        var eraAdministradorActivo = actual.Rol == Roles.Administrador && actual.Activo;
        var sigueSiendoAdministradorActivo = nuevoRol == Roles.Administrador && nuevoActivo;

        if (eraAdministradorActivo
            && !sigueSiendoAdministradorActivo
            && await _usuarios.ContarAdministradoresActivosAsync(ct) <= 1)
        {
            throw new ConflictoException("Debe existir al menos un administrador activo.");
        }
    }

    private static string NormalizarNombreUsuario(string? nombreUsuario)
        => (nombreUsuario ?? string.Empty).Trim().ToLowerInvariant();

    private static string ValidarNombreUsuario(string? nombreUsuario)
    {
        var nombre = NormalizarNombreUsuario(nombreUsuario);

        if (nombre.Length == 0)
            throw new ValidacionException("El nombre de usuario es obligatorio.");

        if (nombre.Length is < 3 or > 50)
            throw new ValidacionException("El nombre de usuario debe tener entre 3 y 50 caracteres.");

        if (!nombre.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-'))
            throw new ValidacionException("El nombre de usuario solo admite letras, números, punto, guion y guion bajo.");

        return nombre;
    }

    private static string ValidarNombreCompleto(string? nombreCompleto)
    {
        var nombre = (nombreCompleto ?? string.Empty).Trim();

        if (nombre.Length == 0)
            throw new ValidacionException("El nombre completo es obligatorio.");

        if (nombre.Length > 120)
            throw new ValidacionException("El nombre completo no puede superar los 120 caracteres.");

        return nombre;
    }

    private static string ValidarRol(string? rol)
    {
        var normalizado = (rol ?? string.Empty).Trim().ToLowerInvariant();

        if (normalizado != Roles.Administrador && normalizado != Roles.Encargado)
            throw new ValidacionException("El rol debe ser 'administrador' o 'encargado'.");

        return normalizado;
    }

    private static string ValidarContrasena(string? contrasena, bool obligatoria)
    {
        if (string.IsNullOrWhiteSpace(contrasena))
        {
            if (obligatoria)
                throw new ValidacionException("La contraseña es obligatoria.");

            return string.Empty;
        }

        if (contrasena.Length < LongitudMinimaContrasena)
            throw new ValidacionException($"La contraseña debe tener al menos {LongitudMinimaContrasena} caracteres.");

        if (contrasena.Length > LongitudMaximaContrasena)
            throw new ValidacionException($"La contraseña no puede superar los {LongitudMaximaContrasena} caracteres.");

        return contrasena;
    }

    private static UsuarioResponse Mapear(Usuario usuario) => new()
    {
        Id = usuario.Id,
        NombreUsuario = usuario.NombreUsuario,
        NombreCompleto = usuario.NombreCompleto,
        Rol = usuario.Rol,
        Activo = usuario.Activo,
        CreadoEn = usuario.CreadoEn
    };
}
