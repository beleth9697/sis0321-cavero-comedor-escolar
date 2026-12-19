using Comedor.Application.Interfaces;
using Comedor.Domain;
using Comedor.Domain.Exceptions;
using Dapper;
using Npgsql;
using NpgsqlTypes;

namespace Comedor.Infrastructure.Repositories;

public sealed class UsuarioRepository : IUsuarioRepository
{
    private const string ColumnasUsuario = """
        id,
        nombre_usuario AS "NombreUsuario",
        nombre_completo AS "NombreCompleto",
        rol,
        activo,
        creado_en AS "CreadoEn"
        """;

    private readonly NpgsqlDataSource _dataSource;

    public UsuarioRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct)
    {
        var sql = $"""
            SELECT {ColumnasUsuario}
            FROM usuario
            ORDER BY nombre_usuario;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var filas = await connection.QueryAsync<Usuario>(
            new CommandDefinition(sql, cancellationToken: ct));

        return filas.AsList();
    }

    public async Task<Usuario?> ObtenerAsync(long id, CancellationToken ct)
    {
        var sql = $"""
            SELECT {ColumnasUsuario}
            FROM usuario
            WHERE id = @id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<Usuario>(
            new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }

    public async Task<CredencialUsuario?> ObtenerCredencialAsync(string nombreUsuario, CancellationToken ct)
    {
        const string sql = """
            SELECT
                id,
                nombre_usuario AS "NombreUsuario",
                nombre_completo AS "NombreCompleto",
                rol,
                activo,
                contrasena_hash AS "HashContrasena"
            FROM usuario
            WHERE nombre_usuario = @nombreUsuario;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<CredencialUsuario>(
            new CommandDefinition(sql, new { nombreUsuario }, cancellationToken: ct));
    }

    public async Task<long> CrearAsync(
        string nombreUsuario,
        string nombreCompleto,
        string hashContrasena,
        string rol,
        CancellationToken ct)
    {
        const string sql = """
            INSERT INTO usuario (nombre_usuario, nombre_completo, contrasena_hash, rol)
            VALUES (@nombreUsuario, @nombreCompleto, @hash, @rol)
            RETURNING id;
            """;

        try
        {
            await using var connection = await _dataSource.OpenConnectionAsync(ct);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("nombreUsuario", nombreUsuario);
            command.Parameters.AddWithValue("nombreCompleto", nombreCompleto);
            command.Parameters.AddWithValue("hash", hashContrasena);
            command.Parameters.AddWithValue("rol", rol);

            var id = await command.ExecuteScalarAsync(ct);
            return Convert.ToInt64(id);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictoException("Ya existe un usuario con ese nombre de usuario.");
        }
    }

    public async Task<bool> ActualizarAsync(
        long id,
        string nombreUsuario,
        string nombreCompleto,
        string? hashContrasena,
        string rol,
        bool activo,
        CancellationToken ct)
    {
        const string sql = """
            UPDATE usuario
            SET nombre_usuario = @nombreUsuario,
                nombre_completo = @nombreCompleto,
                contrasena_hash = COALESCE(@hash, contrasena_hash),
                rol = @rol,
                activo = @activo
            WHERE id = @id;
            """;

        try
        {
            await using var connection = await _dataSource.OpenConnectionAsync(ct);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("id", id);
            command.Parameters.AddWithValue("nombreUsuario", nombreUsuario);
            command.Parameters.AddWithValue("nombreCompleto", nombreCompleto);
            command.Parameters.Add(new NpgsqlParameter("hash", NpgsqlDbType.Text)
            {
                Value = (object?)hashContrasena ?? DBNull.Value
            });
            command.Parameters.AddWithValue("rol", rol);
            command.Parameters.AddWithValue("activo", activo);

            return await command.ExecuteNonQueryAsync(ct) > 0;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictoException("Ya existe un usuario con ese nombre de usuario.");
        }
    }

    public async Task<bool> EliminarAsync(long id, CancellationToken ct)
    {
        const string sql = "DELETE FROM usuario WHERE id = @id;";

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);

        return await command.ExecuteNonQueryAsync(ct) > 0;
    }

    public async Task<int> ContarAdministradoresActivosAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM usuario
            WHERE rol = @rol AND activo;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("rol", Roles.Administrador);

        return Convert.ToInt32(await command.ExecuteScalarAsync(ct));
    }

    public async Task<bool> ExisteAlgunoAsync(CancellationToken ct)
    {
        const string sql = "SELECT EXISTS (SELECT 1 FROM usuario);";

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);

        return (bool)(await command.ExecuteScalarAsync(ct))!;
    }
}
