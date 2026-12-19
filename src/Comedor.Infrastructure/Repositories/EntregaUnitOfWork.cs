using Comedor.Application.Interfaces;
using Comedor.Domain.Exceptions;
using Npgsql;

namespace Comedor.Infrastructure.Repositories;

/// <summary>
/// Implementa la transacción de la entrega.
/// Bloquea la fila del servicio con SELECT ... FOR UPDATE, calcula el saldo
/// desde la vista y solo inserta si la cantidad no supera lo disponible.
/// </summary>
public sealed class EntregaUnitOfWork : IEntregaUnitOfWork, IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;
    private NpgsqlConnection? _connection;
    private NpgsqlTransaction? _transaction;

    public EntregaUnitOfWork(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task BeginAsync(CancellationToken ct)
    {
        _connection = await _dataSource.OpenConnectionAsync(ct);
        _transaction = await _connection.BeginTransactionAsync(ct);
    }

    public async Task<int> BloquearYCalcularDisponiblesAsync(long servicioId, CancellationToken ct)
    {
        var (connection, transaction) = ObtenerTransaccion();

        const string lockSql = "SELECT id FROM servicio WHERE id = @id FOR UPDATE;";
        await using (var lockCommand = new NpgsqlCommand(lockSql, connection, transaction))
        {
            lockCommand.Parameters.AddWithValue("id", servicioId);
            var existe = await lockCommand.ExecuteScalarAsync(ct);
            if (existe is null || existe is DBNull)
                throw new NoEncontradoException($"No existe el servicio {servicioId}.");
        }

        const string saldoSql = "SELECT disponibles FROM v_saldo_servicio WHERE id = @id;";
        await using (var saldoCommand = new NpgsqlCommand(saldoSql, connection, transaction))
        {
            saldoCommand.Parameters.AddWithValue("id", servicioId);
            var valor = await saldoCommand.ExecuteScalarAsync(ct);
            if (valor is null || valor is DBNull)
                throw new NoEncontradoException($"No existe el servicio {servicioId}.");

            return Convert.ToInt32(valor);
        }
    }

    public async Task<long> InsertarEntregaAsync(long servicioId, DateOnly fecha, int raciones, CancellationToken ct)
    {
        var (connection, transaction) = ObtenerTransaccion();

        const string sql = """
            INSERT INTO entrega (servicio_id, fecha, raciones)
            VALUES (@servicioId, @fecha, @raciones)
            RETURNING id;
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("servicioId", servicioId);
        command.Parameters.AddWithValue("fecha", fecha);
        command.Parameters.AddWithValue("raciones", raciones);

        var id = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt64(id);
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        if (_transaction is null) return;

        var transaction = _transaction;
        _transaction = null;

        await transaction.CommitAsync(ct);
        await transaction.DisposeAsync();
    }

    public async Task RollbackAsync(CancellationToken ct)
    {
        if (_transaction is null) return;

        var transaction = _transaction;
        _transaction = null;

        try
        {
            await transaction.RollbackAsync(ct);
        }
        catch (InvalidOperationException)
        {
            // La transacción ya fue completada; no hay nada que revertir.
        }
        finally
        {
            await transaction.DisposeAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null)
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
    }

    private (NpgsqlConnection Connection, NpgsqlTransaction Transaction) ObtenerTransaccion()
    {
        if (_connection is null || _transaction is null)
            throw new InvalidOperationException("La transacción no se inició.");

        return (_connection, _transaction);
    }
}
