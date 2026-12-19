using Comedor.Application.Interfaces;
using Comedor.Domain.Exceptions;
using Npgsql;

namespace Comedor.Infrastructure.Repositories;

public sealed class ServicioRepository : IServicioRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ServicioRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<long> CrearAsync(string nombre, int? reservaMinima, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO servicio (nombre, reserva_minima)
            VALUES (@nombre, @reserva)
            RETURNING id;
            """;

        try
        {
            await using var connection = await _dataSource.OpenConnectionAsync(ct);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("nombre", nombre);
            command.Parameters.AddWithValue("reserva", (object?)reservaMinima ?? DBNull.Value);

            var id = await command.ExecuteScalarAsync(ct);
            return Convert.ToInt64(id);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictoException("Ya existe un servicio con ese nombre.");
        }
    }

    public async Task<bool> ExisteAsync(long id, CancellationToken ct)
    {
        const string sql = "SELECT EXISTS (SELECT 1 FROM servicio WHERE id = @id);";

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);

        return (bool)(await command.ExecuteScalarAsync(ct))!;
    }
}
