-- =====================================================================
-- 03 - Datos de ejemplo (clientes)
-- Se insertan con el mismo procedimiento que usa la aplicacion.
-- Las cedulas son validas (digito verificador correcto).
--
-- Los USUARIOS para iniciar sesion NO estan aqui: la API los crea al
-- arrancar con las contrasenas del archivo .env (no hay secretos en el
-- codigo). Ver INSTRUCCIONES_DESPLIEGUE.txt.
-- =====================================================================
CALL sp_insertar_cliente('Yolanda', 'Rivera',  '1712345675', 'yolanda.rivera@correo.com', '0991234567', 'Av. 10 de Agosto N24-12, Quito');
CALL sp_insertar_cliente('Carlos',  'Mendoza', '0912345675', 'carlos.mendoza@correo.com', '0987654321', 'Malecon 2000 y 9 de Octubre, Guayaquil');
CALL sp_insertar_cliente('Maria',   'Torres',  '0104567896', 'maria.torres@correo.com',   '0976543210', 'Calle Larga 7-45, Cuenca');
CALL sp_insertar_cliente('Jorge',   'Paredes', '1802345676', 'jorge.paredes@correo.com',  '032456789',  'Av. Cevallos y Montalvo, Ambato');
CALL sp_insertar_cliente('Lucia',   'Vera',    '1305678904', 'lucia.vera@correo.com',     '0965432109', 'Av. 4 de Noviembre, Manta');
