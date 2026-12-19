using Comedor.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comedor.Migrations.Persistence.Configurations;

public sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuario", table =>
        {
            table.HasComment(
                "Cuentas de acceso. El administrador gestiona usuarios; el encargado opera el comedor.");
            table.HasCheckConstraint("ck_usuario_nombre_usuario", "btrim(nombre_usuario) <> ''");
            table.HasCheckConstraint("ck_usuario_nombre_completo", "btrim(nombre_completo) <> ''");
            table.HasCheckConstraint(
                "ck_usuario_rol",
                "rol IN ('administrador', 'encargado')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseSerialColumn();

        builder.Property(x => x.NombreUsuario)
            .HasColumnName("nombre_usuario")
            .HasMaxLength(50)
            .IsRequired()
            .HasComment(
                "Identificador de acceso, único y normalizado a minúsculas por la aplicación.");

        builder.Property(x => x.NombreCompleto)
            .HasColumnName("nombre_completo")
            .HasMaxLength(120)
            .IsRequired();

        // La contraseña es un detalle de persistencia: la entidad de dominio no la expone.
        builder.Property<string>("ContrasenaHash")
            .HasColumnName("contrasena_hash")
            .IsRequired()
            .HasComment(
                "Hash PBKDF2-SHA256 con sal e iteraciones; nunca se almacena la contraseña.");

        builder.Property(x => x.Rol)
            .HasColumnName("rol")
            .HasMaxLength(20)
            .IsRequired()
            .HasComment("Rol de autorización: administrador o encargado.");

        builder.Property(x => x.Activo)
            .HasColumnName("activo")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.CreadoEn)
            .HasColumnName("creado_en")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasAlternateKey(x => x.NombreUsuario)
            .HasName("uq_usuario_nombre_usuario");
    }
}
