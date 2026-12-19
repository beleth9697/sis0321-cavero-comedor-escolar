using Comedor.Application.DTOs;
using Comedor.Application.Interfaces;
using Dapper;
using Npgsql;

namespace Comedor.Infrastructure.Repositories;

public sealed class SaldoQuery : ISaldoQuery
{
    private readonly NpgsqlDataSource _dataSource;

    public SaldoQuery(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<IReadOnlyList<ServicioSaldoResponse>> ListarAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT id, nombre, reserva_minima AS "ReservaMinima", disponibles
            FROM v_saldo_servicio
            ORDER BY id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<ServicioSaldoResponse>(
            new CommandDefinition(sql, cancellationToken: ct));

        return rows.AsList();
    }

    public async Task<ServicioSaldoResponse?> ObtenerAsync(long id, CancellationToken ct)
    {
        const string sql = """
            SELECT id, nombre, reserva_minima AS "ReservaMinima", disponibles
            FROM v_saldo_servicio
            WHERE id = @id;
            """;

        await using var connection = await _dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<ServicioSaldoResponse>(
            new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }
}
