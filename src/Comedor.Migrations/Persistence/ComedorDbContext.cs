using Comedor.Domain;
using Microsoft.EntityFrameworkCore;

namespace Comedor.Migrations.Persistence;

public sealed class ComedorDbContext : DbContext
{
    public ComedorDbContext(DbContextOptions<ComedorDbContext> options)
        : base(options)
    {
    }

    public DbSet<Servicio> Servicios => Set<Servicio>();
    public DbSet<Produccion> Producciones => Set<Produccion>();
    public DbSet<Entrega> Entregas => Set<Entrega>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ComedorDbContext).Assembly);
    }
}
