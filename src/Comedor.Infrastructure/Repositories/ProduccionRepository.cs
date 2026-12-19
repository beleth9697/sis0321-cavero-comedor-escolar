using Comedor.Application.Interfaces;
using Comedor.Domain.Exceptions;
using Npgsql;

namespace Comedor.Infrastructure.Repositories;

public sealed class ProduccionRepository : IProduccionRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProduccionRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<long> CrearAsync(long servicioId, DateOnly fecha, int raciones, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO produccion (servicio_id, fecha, raciones)
            VALUES (@servicioId, @fecha, @raciones)
            RETURNING id;
            """;

        try
        {
            await using var connection = await _dataSource.OpenConnectionAsync(ct);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("servicioId", servicioId);
            command.Parameters.AddWithValue("fecha", fecha);
            command.Parameters.AddWithValue("raciones", raciones);

            var id = await command.ExecuteScalarAsync(ct);
            return Convert.ToInt64(id);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new NoEncontradoException($"No existe el servicio {servicioId}.");
        }
    }
}
