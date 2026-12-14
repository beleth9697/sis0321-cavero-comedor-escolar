-- ============================================================================
-- P-13 · Comedor escolar — raciones disponibles
-- Script 01 · Creación del esquema (PostgreSQL 18)
-- Autor: Andrés Israel Cavero Aruquipa
--
-- Orden de ejecución:
--   00_reset.sql → 01_schema.sql → 02_seed.sql → 03_vistas.sql
--
-- Decisiones de diseño:
--   * RN-01: el saldo NO se almacena; se deriva de produccion y entrega.
--   * RN-03: raciones > 0 y fecha plausible (>= 2000-01-01). La fecha futura
--     se valida en la capa de aplicación porque CURRENT_DATE no es inmutable
--     y rompería la reproducibilidad del dataset.
--   * RN-02: el rechazo por saldo insuficiente no puede ser un CHECK porque
--     depende de la suma de varias filas; se evalúa en una transacción de la
--     capa de aplicación.
--   * El nombre del servicio es único y no vacío.
-- ============================================================================

BEGIN;

-- Limpieza idempotente: permite reejecutar el script sobre una base existente.
DROP VIEW IF EXISTS v_alerta_servicio;
DROP VIEW IF EXISTS v_saldo_servicio;
DROP TABLE IF EXISTS entrega CASCADE;
DROP TABLE IF EXISTS produccion CASCADE;
DROP TABLE IF EXISTS servicio CASCADE;

-- ----------------------------------------------------------------------------
-- Maestro: servicio
-- ----------------------------------------------------------------------------
CREATE TABLE servicio (
    id             BIGSERIAL    PRIMARY KEY,
    nombre         VARCHAR(80)  NOT NULL,
    reserva_minima INTEGER      NULL,
    CONSTRAINT uq_servicio_nombre UNIQUE (nombre),
    CONSTRAINT ck_servicio_nombre_no_vacio CHECK (btrim(nombre) <> ''),
    CONSTRAINT ck_servicio_reserva_minima
        CHECK (reserva_minima IS NULL OR reserva_minima >= 0)
);

COMMENT ON TABLE servicio IS
    'Maestro del SUA: servicio del comedor. El saldo no se almacena (RN-01).';
COMMENT ON COLUMN servicio.nombre IS
    'Nombre corto y único del servicio (s1, s2, s3).';
COMMENT ON COLUMN servicio.reserva_minima IS
    'Umbral del SUA. NULL = sin umbral; no genera alerta (RN-05).';

-- ----------------------------------------------------------------------------
-- Evento que suma: produccion
-- ----------------------------------------------------------------------------
CREATE TABLE produccion (
    id          BIGSERIAL PRIMARY KEY,
    servicio_id BIGINT    NOT NULL,
    fecha       DATE      NOT NULL,
    raciones    INTEGER   NOT NULL,
    CONSTRAINT fk_produccion_servicio
        FOREIGN KEY (servicio_id) REFERENCES servicio (id) ON DELETE CASCADE,
    CONSTRAINT ck_produccion_raciones CHECK (raciones > 0),
    CONSTRAINT ck_produccion_fecha CHECK (fecha >= DATE '2000-01-01')
);

COMMENT ON TABLE produccion IS
    'Evento que suma raciones al saldo del servicio (H2).';
COMMENT ON COLUMN produccion.fecha IS
    'Fecha del evento. La fecha futura se valida en la aplicación (RN-03).';

-- ----------------------------------------------------------------------------
-- Evento que resta: entrega
-- ----------------------------------------------------------------------------
CREATE TABLE entrega (
    id          BIGSERIAL PRIMARY KEY,
    servicio_id BIGINT    NOT NULL,
    fecha       DATE      NOT NULL,
    raciones    INTEGER   NOT NULL,
    CONSTRAINT fk_entrega_servicio
        FOREIGN KEY (servicio_id) REFERENCES servicio (id) ON DELETE CASCADE,
    CONSTRAINT ck_entrega_raciones CHECK (raciones > 0),
    CONSTRAINT ck_entrega_fecha CHECK (fecha >= DATE '2000-01-01')
);

COMMENT ON TABLE entrega IS
    'Evento que resta raciones. RN-02 se evalúa en la capa de aplicación.';
COMMENT ON COLUMN entrega.fecha IS
    'Fecha del evento. La fecha futura se valida en la aplicación (RN-03).';

-- ----------------------------------------------------------------------------
-- Índices: aceleran la vista de saldo y las consultas por fecha
-- ----------------------------------------------------------------------------
CREATE INDEX idx_produccion_servicio ON produccion (servicio_id);
CREATE INDEX idx_entrega_servicio    ON entrega (servicio_id);
CREATE INDEX idx_produccion_fecha    ON produccion (fecha);
CREATE INDEX idx_entrega_fecha       ON entrega (fecha);

COMMIT;
