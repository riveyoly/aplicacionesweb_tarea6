-- =====================================================================
-- 01 - Tablas
-- Sistema: Gestion de Clientes con inicio de sesion (Angular + .NET)
-- Autora: Yolanda Rivera
-- =====================================================================

-- Usuarios que pueden iniciar sesion en la aplicacion.
-- La contrasena se guarda como hash PBKDF2 (nunca en texto plano).
CREATE TABLE IF NOT EXISTS usuarios (
    id                 SERIAL       PRIMARY KEY,
    nombre             VARCHAR(100) NOT NULL,
    correo             VARCHAR(120) NOT NULL,
    contrasena_hash    TEXT         NOT NULL,
    rol                VARCHAR(20)  NOT NULL DEFAULT 'Consulta',
    activo             BOOLEAN      NOT NULL DEFAULT TRUE,
    intentos_fallidos  INTEGER      NOT NULL DEFAULT 0,
    bloqueado_hasta    TIMESTAMPTZ  NULL,
    ultimo_acceso      TIMESTAMPTZ  NULL,
    fecha_creacion     TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_usuarios_correo UNIQUE (correo),
    CONSTRAINT ck_usuarios_rol CHECK (rol IN ('Administrador', 'Consulta')),
    CONSTRAINT ck_usuarios_intentos CHECK (intentos_fallidos >= 0)
);

-- Entidad elegida para la tarea: CLIENTES
CREATE TABLE IF NOT EXISTS clientes (
    id              SERIAL       PRIMARY KEY,
    nombres         VARCHAR(80)  NOT NULL,
    apellidos       VARCHAR(80)  NOT NULL,
    cedula          CHAR(10)     NOT NULL,
    correo          VARCHAR(120) NOT NULL,
    telefono        VARCHAR(10)  NOT NULL,
    direccion       VARCHAR(200) NOT NULL,
    fecha_registro  TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_clientes_cedula UNIQUE (cedula),
    CONSTRAINT uq_clientes_correo UNIQUE (correo),
    CONSTRAINT ck_clientes_cedula CHECK (cedula ~ '^[0-9]{10}$'),
    CONSTRAINT ck_clientes_telefono CHECK (telefono ~ '^[0-9]{7,10}$'),
    CONSTRAINT ck_clientes_nombres CHECK (char_length(trim(nombres)) >= 2),
    CONSTRAINT ck_clientes_apellidos CHECK (char_length(trim(apellidos)) >= 2),
    CONSTRAINT ck_clientes_direccion CHECK (char_length(trim(direccion)) >= 5)
);

CREATE INDEX IF NOT EXISTS ix_clientes_apellidos ON clientes (apellidos, nombres);

-- Sesiones iniciadas (Tarea 6: la sesion se valida desde el backend).
-- Se guarda el HASH SHA-256 del identificador de sesion, nunca el valor
-- real que viaja cifrado en la cookie YolandaSesion.
CREATE TABLE IF NOT EXISTS sesiones (
    id                SERIAL       PRIMARY KEY,
    sid_hash          CHAR(64)     NOT NULL,
    usuario_id        INTEGER      NOT NULL REFERENCES usuarios (id) ON DELETE CASCADE,
    creada            TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    ultima_actividad  TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    expira            TIMESTAMPTZ  NOT NULL,
    cerrada           TIMESTAMPTZ  NULL,
    CONSTRAINT uq_sesiones_sid UNIQUE (sid_hash)
);

CREATE INDEX IF NOT EXISTS ix_sesiones_usuario ON sesiones (usuario_id);
