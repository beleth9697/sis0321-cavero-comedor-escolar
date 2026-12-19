using Comedor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comedor.Migrations.Persistence.Configurations;

public sealed class ProduccionConfiguration : IEntityTypeConfiguration<Produccion>
{
    public void Configure(EntityTypeBuilder<Produccion> builder)
    {
        builder.ToTable("produccion", table =>
        {
            table.HasComment("Evento que suma raciones al saldo del servicio (H2).");
            table.HasCheckConstraint("ck_produccion_raciones", "raciones > 0");
            table.HasCheckConstraint("ck_produccion_fecha", "fecha >= DATE '2000-01-01'");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseSerialColumn();

        builder.Property(x => x.ServicioId)
            .HasColumnName("servicio_id")
            .IsRequired();

        builder.Property(x => x.Fecha)
            .HasColumnName("fecha")
            .HasColumnType("date")
            .IsRequired()
            .HasComment("Fecha del evento. La fecha futura se valida en la aplicación (RN-03).");

        builder.Property(x => x.Raciones)
            .HasColumnName("raciones")
            .IsRequired();

        builder.HasOne<Servicio>()
            .WithMany()
            .HasForeignKey(x => x.ServicioId)
            .HasConstraintName("fk_produccion_servicio")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.ServicioId)
            .HasDatabaseName("idx_produccion_servicio");

        builder.HasIndex(x => x.Fecha)
            .HasDatabaseName("idx_produccion_fecha");
    }
}
