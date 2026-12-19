using Comedor.Migrations.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Comedor.Migrations;

/// <summary>
/// Punto de entrada para aplicar las migraciones desde la API.
/// </summary>
public static class MigradorBaseDatos
{
    public static async Task MigrarAsync(string connectionString, CancellationToken ct = default)
    {
        var options = new DbContextOptionsBuilder<ComedorDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new ComedorDbContext(options);
        await db.Database.MigrateAsync(ct);
    }
}
