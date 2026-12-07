-- =====================================================================
-- 02 - Procedimientos almacenados y funciones
-- La API .NET solo accede a los datos a traves de estos objetos.
-- =====================================================================

-- ---------------------------------------------------------------------
-- CLIENTES - SELECCIONAR
-- Devuelve los clientes ordenados por apellidos. Si p_buscar tiene texto,
-- filtra por nombres, apellidos o cedula (sin distinguir mayusculas).
--   SELECT * FROM fn_listar_clientes(NULL);
--   SELECT * FROM fn_listar_clientes('rivera');
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_listar_clientes(p_buscar VARCHAR DEFAULT NULL)
RETURNS TABLE (
    id              INTEGER,
    nombres         VARCHAR,
    apellidos       VARCHAR,
    cedula          CHAR(10),
    correo          VARCHAR,
    telefono        VARCHAR,
    direccion       VARCHAR,
    fecha_registro  TIMESTAMPTZ
)
LANGUAGE sql
STABLE
AS $$
    SELECT c.id, c.nombres, c.apellidos, c.cedula, c.correo,
           c.telefono, c.direccion, c.fecha_registro
    FROM clientes c
    WHERE p_buscar IS NULL
       OR trim(p_buscar) = ''
       OR c.nombres   ILIKE '%' || trim(p_buscar) || '%'
       OR c.apellidos ILIKE '%' || trim(p_buscar) || '%'
       OR c.cedula    LIKE  '%' || trim(p_buscar) || '%'
    ORDER BY c.apellidos, c.nombres;
$$;

-- ---------------------------------------------------------------------
-- CLIENTES - CREAR
-- Inserta un cliente y devuelve su id y fecha de registro en los
-- parametros de salida p_id y p_fecha_registro.
--   CALL sp_insertar_cliente('Ana', 'Lopez', '1709876542',
--        'ana@correo.com', '0991234567', 'Av. Amazonas N23', NULL, NULL);
-- Si la cedula o el correo ya existen, PostgreSQL lanza el error 23505
-- (unique_violation) y la API responde 409 Conflict.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE sp_insertar_cliente(
    p_nombres    VARCHAR,
    p_apellidos  VARCHAR,
    p_cedula     VARCHAR,
    p_correo     VARCHAR,
    p_telefono   VARCHAR,
    p_direccion  VARCHAR,
    INOUT p_id             INTEGER     DEFAULT NULL,
    INOUT p_fecha_registro TIMESTAMPTZ DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO clientes (nombres, apellidos, cedula, correo, telefono, direccion)
    VALUES (trim(p_nombres), trim(p_apellidos), trim(p_cedula),
            lower(trim(p_correo)), trim(p_telefono), trim(p_direccion))
    RETURNING id, fecha_registro INTO p_id, p_fecha_registro;
END;
$$;

-- ---------------------------------------------------------------------
-- USUARIOS - leer por correo (inicio de sesion)
-- ---------------------------------------------------------------------
CREATE OR REPLACE FUNCTION fn_usuario_por_correo(p_correo VARCHAR)
RETURNS TABLE (
    id                 INTEGER,
    nombre             VARCHAR,
    correo             VARCHAR,
    contrasena_hash    TEXT,
    rol                VARCHAR,
    activo             BOOLEAN,
    intentos_fallidos  INTEGER,
    bloqueado_hasta    TIMESTAMPTZ
)
LANGUAGE sql
STABLE
AS $$
    SELECT u.id, u.nombre, u.correo, u.contrasena_hash, u.rol,
           u.activo, u.intentos_fallidos, u.bloqueado_hasta
    FROM usuarios u
    WHERE u.correo = lower(trim(p_correo));
$$;

-- ---------------------------------------------------------------------
-- USUARIOS - registrar un intento fallido
-- Suma 1 al contador. Al llegar a p_maximo bloquea la cuenta p_minutos
-- y reinicia el contador. Devuelve los intentos y el bloqueo actuales.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE sp_registrar_login_fallido(
    p_usuario_id            INTEGER,
    p_maximo                INTEGER,
    p_minutos               INTEGER,
    INOUT p_intentos        INTEGER     DEFAULT NULL,
    INOUT p_bloqueado_hasta TIMESTAMPTZ DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE usuarios
       SET intentos_fallidos = intentos_fallidos + 1
     WHERE id = p_usuario_id
    RETURNING intentos_fallidos INTO p_intentos;

    IF p_intentos >= p_maximo THEN
        UPDATE usuarios
           SET bloqueado_hasta   = NOW() + make_interval(mins => p_minutos),
               intentos_fallidos = 0
         WHERE id = p_usuario_id
        RETURNING bloqueado_hasta INTO p_bloqueado_hasta;
    ELSE
        p_bloqueado_hasta := NULL;
    END IF;
END;
$$;

-- ---------------------------------------------------------------------
-- USUARIOS - registrar un inicio de sesion correcto
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE sp_registrar_login_exitoso(p_usuario_id INTEGER)
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE usuarios
       SET intentos_fallidos = 0,
           bloqueado_hasta   = NULL,
           ultimo_acceso     = NOW()
     WHERE id = p_usuario_id;
END;
$$;

-- ---------------------------------------------------------------------
-- USUARIOS - crear si no existe. La API lo llama al arrancar para crear
-- los usuarios de ejemplo con las contrasenas definidas en .env
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE sp_crear_usuario_si_no_existe(
    p_nombre          VARCHAR,
    p_correo          VARCHAR,
    p_contrasena_hash TEXT,
    p_rol             VARCHAR
)
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO usuarios (nombre, correo, contrasena_hash, rol)
    VALUES (trim(p_nombre), lower(trim(p_correo)), p_contrasena_hash, p_rol)
    ON CONFLICT (correo) DO NOTHING;
END;
$$;

-- ---------------------------------------------------------------------
-- SESIONES - crear (al iniciar sesion)
-- Registra la sesion y devuelve cuando vence.
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE sp_crear_sesion(
    p_sid_hash    VARCHAR,
    p_usuario_id  INTEGER,
    p_minutos     INTEGER,
    INOUT p_expira TIMESTAMPTZ DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
BEGIN
    INSERT INTO sesiones (sid_hash, usuario_id, expira)
    VALUES (p_sid_hash, p_usuario_id, NOW() + make_interval(mins => p_minutos))
    RETURNING expira INTO p_expira;
END;
$$;

-- ---------------------------------------------------------------------
-- SESIONES - validar (en cada peticion a la API)
-- Devuelve el usuario si la sesion existe, no esta cerrada, no vencio y
-- el usuario sigue activo. Sin filas = sesion invalida.
-- p_extender = TRUE (actividad del usuario): extiende el vencimiento.
-- p_extender = FALSE (verificacion automatica de la app): solo consulta,
-- asi una pestana abierta sin uso igual expira por inactividad.
--   SELECT * FROM fn_validar_sesion('<hash>', 20, TRUE);
-- ---------------------------------------------------------------------
DROP FUNCTION IF EXISTS fn_validar_sesion(VARCHAR, INTEGER);

CREATE OR REPLACE FUNCTION fn_validar_sesion(
    p_sid_hash  VARCHAR,
    p_minutos   INTEGER,
    p_extender  BOOLEAN DEFAULT TRUE
)
RETURNS TABLE (
    usuario_id  INTEGER,
    nombre      VARCHAR,
    correo      VARCHAR,
    rol         VARCHAR,
    expira      TIMESTAMPTZ
)
LANGUAGE plpgsql
AS $$
#variable_conflict use_column
BEGIN
    RETURN QUERY
    UPDATE sesiones s
       SET ultima_actividad = CASE WHEN p_extender THEN NOW() ELSE s.ultima_actividad END,
           expira           = CASE WHEN p_extender
                                   THEN NOW() + make_interval(mins => p_minutos)
                                   ELSE s.expira END
      FROM usuarios u
     WHERE s.sid_hash  = p_sid_hash
       AND s.cerrada  IS NULL
       AND s.expira    > NOW()
       AND u.id        = s.usuario_id
       AND u.activo
    RETURNING u.id, u.nombre, u.correo, u.rol, s.expira;
END;
$$;

-- ---------------------------------------------------------------------
-- SESIONES - cerrar (logout, o nombre alterado en el navegador)
-- ---------------------------------------------------------------------
CREATE OR REPLACE PROCEDURE sp_cerrar_sesion(p_sid_hash VARCHAR)
LANGUAGE plpgsql
AS $$
BEGIN
    UPDATE sesiones
       SET cerrada = NOW()
     WHERE sid_hash = p_sid_hash
       AND cerrada IS NULL;
END;
$$;
