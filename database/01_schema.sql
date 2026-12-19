-- ============================================================================
-- archivo de script inicial de la base de datos:

-- ============================================================================

BEGIN;


DROP VIEW IF EXISTS v_alerta_servicio;
DROP VIEW IF EXISTS v_saldo_servicio;
DROP TABLE IF EXISTS entrega CASCADE;
DROP TABLE IF EXISTS produccion CASCADE;
DROP TABLE IF EXISTS servicio CASCADE;
DROP TABLE IF EXISTS usuario CASCADE;

-- ----------------------------------------------------------------------------
-- Seguridad: usuario
-- ----------------------------------------------------------------------------
CREATE TABLE usuario (
    id               BIGSERIAL    PRIMARY KEY,
    nombre_usuario   VARCHAR(50)  NOT NULL,
    nombre_completo  VARCHAR(120) NOT NULL,
    contrasena_hash  TEXT         NOT NULL,
    rol              VARCHAR(20)  NOT NULL,
    activo           BOOLEAN      NOT NULL DEFAULT TRUE,
    creado_en        TIMESTAMPTZ  NOT NULL DEFAULT now(),
    CONSTRAINT uq_usuario_nombre_usuario UNIQUE (nombre_usuario),
    CONSTRAINT ck_usuario_nombre_usuario CHECK (btrim(nombre_usuario) <> ''),
    CONSTRAINT ck_usuario_nombre_completo CHECK (btrim(nombre_completo) <> ''),
    CONSTRAINT ck_usuario_rol CHECK (rol IN ('administrador', 'encargado'))
);

COMMENT ON TABLE usuario IS
    'Cuentas de acceso. El administrador gestiona usuarios; el encargado opera el comedor.';
COMMENT ON COLUMN usuario.nombre_usuario IS
    'Identificador de acceso, único y normalizado a minúsculas por la aplicación.';
COMMENT ON COLUMN usuario.contrasena_hash IS
    'Hash PBKDF2-SHA256 con sal e iteraciones; nunca se almacena la contraseña.';
COMMENT ON COLUMN usuario.rol IS
    'Rol de autorización: administrador o encargado.';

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
