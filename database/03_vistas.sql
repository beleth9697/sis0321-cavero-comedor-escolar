-- ============================================================================
-- P-13 · Comedor escolar — raciones disponibles
-- Script 03 · Vistas derivadas (PostgreSQL 18)
-- Autor: Andrés Israel Cavero Aruquipa
--
-- Orden de ejecución:
--   00_reset.sql → 01_schema.sql → 02_seed.sql → 03_vistas.sql
--
-- RN-01: el saldo se calcula desde produccion y entrega; no se almacena.
-- ============================================================================

BEGIN;

-- Vista de saldo derivado (H4 / RN-01).
-- El saldo NO se almacena: se calcula desde produccion y entrega.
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

-- Vista de alerta estricta y brecha (RN-04, RN-05).
-- En el Avance 1 se usa para verificar el dataset; el panel llega en el Sprint 2.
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

COMMIT;
