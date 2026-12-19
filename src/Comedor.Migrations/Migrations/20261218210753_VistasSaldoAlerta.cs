using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comedor.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class VistasSaldoAlerta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE VIEW v_saldo_servicio AS
                SELECT
                    s.id,
                    s.nombre,
                    s.reserva_minima,
                    COALESCE(p.total_produccion, 0) - COALESCE(e.total_entrega, 0) AS disponibles
                FROM servicio s
                LEFT JOIN (
                    SELECT servicio_id, SUM(raciones) AS total_produccion
                    FROM produccion
                    GROUP BY servicio_id
                ) p ON p.servicio_id = s.id
                LEFT JOIN (
                    SELECT servicio_id, SUM(raciones) AS total_entrega
                    FROM entrega
                    GROUP BY servicio_id
                ) e ON e.servicio_id = s.id;
                """);

            migrationBuilder.Sql("""
                CREATE OR REPLACE VIEW v_alerta_servicio AS
                SELECT
                    id,
                    nombre,
                    reserva_minima,
                    disponibles,
                    (reserva_minima - disponibles) AS brecha
                FROM v_saldo_servicio
                WHERE reserva_minima IS NOT NULL
                  AND disponibles < reserva_minima;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS v_alerta_servicio;");
            migrationBuilder.Sql("DROP VIEW IF EXISTS v_saldo_servicio;");
        }
    }
}
