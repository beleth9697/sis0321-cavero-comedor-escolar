using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Comedor.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "servicio",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    nombre = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false, comment: "Nombre corto y único del servicio (s1, s2, s3)."),
                    reserva_minima = table.Column<int>(type: "integer", nullable: true, comment: "Umbral del SUA. NULL = sin umbral; no genera alerta (RN-05).")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_servicio", x => x.id);
                    table.UniqueConstraint("uq_servicio_nombre", x => x.nombre);
                    table.CheckConstraint("ck_servicio_nombre_no_vacio", "btrim(nombre) <> ''");
                    table.CheckConstraint("ck_servicio_reserva_minima", "reserva_minima IS NULL OR reserva_minima >= 0");
                },
                comment: "Maestro del SUA: servicio del comedor. El saldo no se almacena (RN-01).");

            migrationBuilder.CreateTable(
                name: "usuario",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    nombre_usuario = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "Identificador de acceso, único y normalizado a minúsculas por la aplicación."),
                    nombre_completo = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    rol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "Rol de autorización: administrador o encargado."),
                    activo = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    creado_en = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    contrasena_hash = table.Column<string>(type: "text", nullable: false, comment: "Hash PBKDF2-SHA256 con sal e iteraciones; nunca se almacena la contraseña.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario", x => x.id);
                    table.UniqueConstraint("uq_usuario_nombre_usuario", x => x.nombre_usuario);
                    table.CheckConstraint("ck_usuario_nombre_completo", "btrim(nombre_completo) <> ''");
                    table.CheckConstraint("ck_usuario_nombre_usuario", "btrim(nombre_usuario) <> ''");
                    table.CheckConstraint("ck_usuario_rol", "rol IN ('administrador', 'encargado')");
                },
                comment: "Cuentas de acceso. El administrador gestiona usuarios; el encargado opera el comedor.");

            migrationBuilder.CreateTable(
                name: "entrega",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    servicio_id = table.Column<long>(type: "bigint", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false, comment: "Fecha del evento. La fecha futura se valida en la aplicación (RN-03)."),
                    raciones = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_entrega", x => x.id);
                    table.CheckConstraint("ck_entrega_fecha", "fecha >= DATE '2000-01-01'");
                    table.CheckConstraint("ck_entrega_raciones", "raciones > 0");
                    table.ForeignKey(
                        name: "fk_entrega_servicio",
                        column: x => x.servicio_id,
                        principalTable: "servicio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Evento que resta raciones. RN-02 se evalúa en la capa de aplicación.");

            migrationBuilder.CreateTable(
                name: "produccion",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.SerialColumn),
                    servicio_id = table.Column<long>(type: "bigint", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false, comment: "Fecha del evento. La fecha futura se valida en la aplicación (RN-03)."),
                    raciones = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_produccion", x => x.id);
                    table.CheckConstraint("ck_produccion_fecha", "fecha >= DATE '2000-01-01'");
                    table.CheckConstraint("ck_produccion_raciones", "raciones > 0");
                    table.ForeignKey(
                        name: "fk_produccion_servicio",
                        column: x => x.servicio_id,
                        principalTable: "servicio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Evento que suma raciones al saldo del servicio (H2).");

            migrationBuilder.CreateIndex(
                name: "idx_entrega_fecha",
                table: "entrega",
                column: "fecha");

            migrationBuilder.CreateIndex(
                name: "idx_entrega_servicio",
                table: "entrega",
                column: "servicio_id");

            migrationBuilder.CreateIndex(
                name: "idx_produccion_fecha",
                table: "produccion",
                column: "fecha");

            migrationBuilder.CreateIndex(
                name: "idx_produccion_servicio",
                table: "produccion",
                column: "servicio_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "entrega");

            migrationBuilder.DropTable(
                name: "produccion");

            migrationBuilder.DropTable(
                name: "usuario");

            migrationBuilder.DropTable(
                name: "servicio");
        }
    }
}
