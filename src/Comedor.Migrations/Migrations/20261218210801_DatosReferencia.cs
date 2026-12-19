using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Comedor.Migrations.Migrations
{
    /// <inheritdoc />
    public partial class DatosReferencia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO servicio (nombre, reserva_minima) VALUES
                    ('s1', 10),
                    ('s2', 10),
                    ('s3', NULL)
                ON CONFLICT (nombre) DO NOTHING;

                INSERT INTO produccion (servicio_id, fecha, raciones)
                SELECT s.id, DATE '2026-12-07', v.raciones
                FROM (VALUES
                    ('s1', 20),
                    ('s2', 30),
                    ('s3', 40)
                ) AS v (nombre, raciones)
                JOIN servicio s ON s.nombre = v.nombre
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM produccion p
                    WHERE p.servicio_id = s.id
                      AND p.fecha = DATE '2026-12-07'
                )
                ORDER BY s.id;

                INSERT INTO entrega (servicio_id, fecha, raciones)
                SELECT s.id, DATE '2026-12-08', v.raciones
                FROM (VALUES
                    ('s1', 14),
                    ('s2', 20),
                    ('s3', 15)
                ) AS v (nombre, raciones)
                JOIN servicio s ON s.nombre = v.nombre
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM entrega e
                    WHERE e.servicio_id = s.id
                      AND e.fecha = DATE '2026-12-08'
                )
                ORDER BY s.id;

                SELECT setval(
                    pg_get_serial_sequence('servicio', 'id'),
                    GREATEST((SELECT COALESCE(MAX(id), 1) FROM servicio), 1));
                SELECT setval(
                    pg_get_serial_sequence('produccion', 'id'),
                    GREATEST((SELECT COALESCE(MAX(id), 1) FROM produccion), 1));
                SELECT setval(
                    pg_get_serial_sequence('entrega', 'id'),
                    GREATEST((SELECT COALESCE(MAX(id), 1) FROM entrega), 1));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM entrega
                WHERE fecha = DATE '2026-12-08'
                  AND servicio_id IN (SELECT id FROM servicio WHERE nombre IN ('s1', 's2', 's3'));

                DELETE FROM produccion
                WHERE fecha = DATE '2026-12-07'
                  AND servicio_id IN (SELECT id FROM servicio WHERE nombre IN ('s1', 's2', 's3'));

                DELETE FROM servicio WHERE nombre IN ('s1', 's2', 's3');
                """);
        }
    }
}
