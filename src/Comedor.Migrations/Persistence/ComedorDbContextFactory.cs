using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Comedor.Migrations.Persistence;

/// <summary>
/// Permite que las herramientas de EF Core (dotnet ef) construyan el contexto
/// sin levantar la API ni necesitar una base de datos en ejecución.
/// </summary>
public sealed class ComedorDbContextFactory : IDesignTimeDbContextFactory<ComedorDbContext>
{
    public ComedorDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Comedor")
            ?? "Host=localhost;Port=5433;Database=comedor;Username=postgres;Password=CHANGE_ME";

        var options = new DbContextOptionsBuilder<ComedorDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ComedorDbContext(options);
    }
}
