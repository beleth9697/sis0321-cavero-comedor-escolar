-- ============================================================================
-- P-13 · Comedor escolar — raciones disponibles
-- Script 02 · Dataset dorado (semilla)
-- Autor: Andrés Israel Cavero Aruquipa
--
-- Cálculo manual:
--   s1: 20 producidas - 14 entregadas =  6; reserva 10 -> 6 < 10 -> ALERTA, brecha 4
--   s2: 30 producidas - 20 entregadas = 10; reserva 10 -> 10 = 10 -> sin alerta (RN-04)
--   s3: 40 producidas - 15 entregadas = 25; reserva NULL -> sin alerta (RN-05)
--
-- Regla de reproducibilidad: fechas fijas (07/12/2026 y 08/12/2026), nunca
-- CURRENT_DATE. El script es reejecutable y deja la base en 6 / 10 / 25.
-- ============================================================================

BEGIN;

-- Deja la base en el estado dorado aunque ya tenga datos.
TRUNCATE TABLE entrega, produccion, servicio RESTART IDENTITY CASCADE;

-- Maestro: los tres casos del enunciado.
INSERT INTO servicio (nombre, reserva_minima) VALUES
    ('s1', 10),
    ('s2', 10),
    ('s3', NULL);

-- Evento que suma: producción del 07/12/2026.
-- ORDER BY s.id hace deterministas los ids de los eventos (1, 2, 3).
INSERT INTO produccion (servicio_id, fecha, raciones)
SELECT s.id, DATE '2026-12-07', v.raciones
FROM (VALUES
    ('s1', 20),
    ('s2', 30),
    ('s3', 40)
) AS v (nombre, raciones)
JOIN servicio s ON s.nombre = v.nombre
ORDER BY s.id;

-- Evento que resta: entregas del 08/12/2026.
INSERT INTO entrega (servicio_id, fecha, raciones)
SELECT s.id, DATE '2026-12-08', v.raciones
FROM (VALUES
    ('s1', 14),
    ('s2', 20),
    ('s3', 15)
) AS v (nombre, raciones)
JOIN servicio s ON s.nombre = v.nombre
ORDER BY s.id;

COMMIT;

-- Verificación de la semilla: debe devolver 6, 10 y 25.
-- Se calcula desde las tablas porque las vistas se crean en 03_vistas.sql.
SELECT
    s.nombre,
    s.reserva_minima,
    COALESCE((SELECT SUM(p.raciones) FROM produccion p WHERE p.servicio_id = s.id), 0)
        - COALESCE((SELECT SUM(e.raciones) FROM entrega e WHERE e.servicio_id = s.id), 0)
        AS disponibles
FROM servicio s
ORDER BY s.id;
