using Comedor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comedor.Migrations.Persistence.Configurations;

public sealed class ServicioConfiguration : IEntityTypeConfiguration<Servicio>
{
    public void Configure(EntityTypeBuilder<Servicio> builder)
    {
        builder.ToTable("servicio", table =>
        {
            table.HasComment("Maestro del SUA: servicio del comedor. El saldo no se almacena (RN-01).");
            table.HasCheckConstraint("ck_servicio_nombre_no_vacio", "btrim(nombre) <> ''");
            table.HasCheckConstraint(
                "ck_servicio_reserva_minima",
                "reserva_minima IS NULL OR reserva_minima >= 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseSerialColumn();

        builder.Property(x => x.Nombre)
            .HasColumnName("nombre")
            .HasMaxLength(80)
            .IsRequired()
            .HasComment("Nombre corto y único del servicio (s1, s2, s3).");

        builder.Property(x => x.ReservaMinima)
            .HasColumnName("reserva_minima")
            .HasComment("Umbral del SUA. NULL = sin umbral; no genera alerta (RN-05).");

        builder.HasAlternateKey(x => x.Nombre)
            .HasName("uq_servicio_nombre");
    }
}
