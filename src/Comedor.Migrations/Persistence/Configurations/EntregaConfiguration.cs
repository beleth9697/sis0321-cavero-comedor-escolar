using Comedor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comedor.Migrations.Persistence.Configurations;

public sealed class EntregaConfiguration : IEntityTypeConfiguration<Entrega>
{
    public void Configure(EntityTypeBuilder<Entrega> builder)
    {
        builder.ToTable("entrega", table =>
        {
            table.HasComment("Evento que resta raciones. RN-02 se evalúa en la capa de aplicación.");
            table.HasCheckConstraint("ck_entrega_raciones", "raciones > 0");
            table.HasCheckConstraint("ck_entrega_fecha", "fecha >= DATE '2000-01-01'");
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
            .HasConstraintName("fk_entrega_servicio")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.ServicioId)
            .HasDatabaseName("idx_entrega_servicio");

        builder.HasIndex(x => x.Fecha)
            .HasDatabaseName("idx_entrega_fecha");
    }
}
