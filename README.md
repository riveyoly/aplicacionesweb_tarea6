# Login en Angular y .NET con nombre en localStorage y sesión validada desde el backend

Semana 6 · Tarea 1 — Yolanda Rivera

Aplicación **Angular 20** + API **ASP.NET Core (.NET 10)** + **PostgreSQL**:

- Al iniciar sesión, Angular **guarda el nombre del usuario en `localStorage`**
  (clave `gc_nombre_usuario`).
- La **sesión se valida desde el backend**: cada sesión se registra en la tabla `sesiones`
  de PostgreSQL y el endpoint `POST /api/auth/validar-sesion` confirma que sigue vigente y
  que el nombre guardado en el navegador le pertenece. Si alguien altera el `localStorage`,
  el backend cierra la sesión.
- Con la sesión iniciada se **listan e insertan clientes** mediante procedimientos
  almacenados.

![Demo](docs/demo.gif)

## Contenido

- [Cómo funciona](#cómo-funciona)
- [Qué cubre de la rúbrica](#qué-cubre-de-la-rúbrica)
- [Estructura del repositorio](#estructura-del-repositorio)
- [Requisitos](#requisitos)
- [Variables de entorno](#variables-de-entorno)
- [Pasos: base de datos, .NET y Angular](#pasos-base-de-datos-net-y-angular)
- [Pruebas (.http, Postman, xUnit, Angular)](#pruebas-http-postman-xunit-angular)
- [API](#api)

## Cómo funciona

```
 Navegador (Angular)                          API .NET                        PostgreSQL
 ───────────────────                          ────────                        ──────────
 1. POST /api/auth/login  ───────────────────► verifica contraseña (hash)  ──► fn_usuario_por_correo
                                               crea sesión (sid aleatorio) ──► sp_crear_sesion (guarda SHA-256 del sid)
    ◄── cookie YolandaSesion (HttpOnly) ──────
    localStorage.gc_nombre_usuario = "Yolanda Rivera"

 2. POST /api/auth/validar-sesion  ──────────► en cada petición:           ──► fn_validar_sesion
    { nombreUsuario: <localStorage> }           ¿sesión vigente y no cerrada?
                                                ¿el nombre coincide?
    ◄── 200 válida | 401 vencida | 403 nombre alterado (cierra la sesión)  ──► sp_cerrar_sesion

 3. POST /api/auth/logout  ──────────────────► cierra la sesión            ──► sp_cerrar_sesion
    localStorage.removeItem("gc_nombre_usuario")
```

Cuándo valida Angular la sesión con el backend:

| Momento | Cómo |
|---|---|
| Al abrir o recargar la app | `provideAppInitializer` → `AuthService.inicializar()` |
| Al entrar a una ruta protegida | `authGuard` |
| Cada 60 segundos y al volver a la pestaña | `VigilanteSesionService` (verificación **pasiva**: no extiende la sesión) |
| Cuando otra pestaña cierra sesión o cambia el `localStorage` | evento `storage` |
| A pedido | botón **Validar sesión ahora** en el inicio |

En `localStorage` **solo** se guarda el nombre. Nunca tokens ni contraseñas: la sesión viaja en
la cookie `YolandaSesion` (`HttpOnly`, `Secure`, `SameSite=Strict`), que JavaScript no puede
leer. El `localStorage` es solo un dato de presentación; quien decide si hay sesión es el
backend.

## Qué cubre de la rúbrica

| Criterio | Implementación |
|---|---|
| **1. Autenticación** | Login completo; rutas protegidas (`authGuard`, `rolGuard`); logout que cierra la sesión en la base, borra la cookie y el `localStorage`; credenciales inválidas (401 con intentos restantes); bloqueo tras 5 intentos (429); expiración por inactividad (20 min) |
| **2. Cookies y sesión segura** | Cookie `YolandaSesion` `HttpOnly`/`Secure`/`SameSite=Strict`; sesión regenerada en cada login; CSRF/XSRF (`XSRF-TOKEN` + `X-XSRF-TOKEN`); `withCredentials`; en la base solo el hash SHA-256 del identificador |
| **3. Arquitectura** | Angular: servicios, interceptores, guards y estado centralizado con signals (`SesionStore`, `ClientesStore`). .NET: `Controllers → Services → Repositories` con inyección de dependencias. Sin secretos en el código (`.env`) |
| **4. UX y validación** | Formularios reactivos con mensajes claros, botón deshabilitado, etiquetas y `aria-*`, navegación post-login (`?volver=`), avisos de sesión vencida, cerrada o alterada |
| **5. Errores y pruebas** | 200/201/400/401/403/409/429 con `ProblemDetails`; 59 pruebas xUnit, 31 pruebas Angular, colección Postman (27 peticiones, 56 aserciones) |
| **6. Entregables** | Este README, `.env.example`, `GestionClientes.Api.http`, colección Postman, demo `docs/demo.gif` |

## Estructura del repositorio

```
GestionClientes/
├── README.md
├── INSTRUCCIONES_DESPLIEGUE.txt       Pasos de despliegue en texto plano
├── .env.example                       Variables necesarias (sin valores secretos)
├── database/
│   ├── 00_crear_base_datos.sql        Crea la base gestion_clientes
│   ├── 01_esquema.sql                 Tablas usuarios, clientes y sesiones
│   ├── 02_procedimientos.sql          Procedimientos almacenados
│   ├── 03_datos.sql                   Clientes de ejemplo (incluye Yolanda Rivera)
│   └── SCRIPT_BASE_DATOS_GESTION_CLIENTES.sql   01 + 02 + 03 en un solo archivo
├── backend/
│   ├── GestionClientes.slnx
│   ├── GestionClientes.Api/
│   │   ├── Program.cs                 DI, cookie, validación de sesión, CSRF
│   │   ├── Controllers/               AuthController (login, validar-sesion, logout), ClientesController
│   │   ├── Services/                  AuthService, SesionService, ClienteService
│   │   ├── Repositories/              UsuarioRepository, SesionRepository, ClienteRepository
│   │   ├── Security/                  Csrf, ValidarCsrfFilter, SesionUsuario, SembradorUsuarios
│   │   ├── Validation/                CedulaEcuatoriana, ClienteValidator
│   │   ├── Models/
│   │   └── GestionClientes.Api.http   Pruebas manuales
│   └── GestionClientes.Api.Tests/     Pruebas xUnit
├── frontend/                          Angular 20
│   └── src/app/
│       ├── core/services/             AlmacenamientoLocalService (localStorage), AuthService,
│       │                              VigilanteSesionService, ClienteService
│       ├── core/state/                SesionStore, ClientesStore
│       ├── core/interceptors/         credenciales (withCredentials), errores
│       ├── core/guards/               authGuard, invitadoGuard, rolGuard
│       ├── core/validators/
│       ├── features/                  login, inicio, clientes (lista y nuevo)
│       └── layout/                    barra de navegación y avisos
├── postman/                           Colección y entorno
└── docs/                              demo.gif
```

## Requisitos

| Herramienta | Versión | Comprobar |
|---|---|---|
| PostgreSQL + pgAdmin | 15 o superior | — |
| SDK de .NET | 10 | `dotnet --list-sdks` |
| Node.js | 22 | `node --version` |
| Navegador | Chrome, Edge o Firefox | — |

## Variables de entorno

Copie `.env.example` como `.env` en la raíz y complete las contraseñas. `.env` está en
`.gitignore` y la API lo lee al arrancar.

| Variable | Uso | Ejemplo |
|---|---|---|
| `DB_HOST`, `DB_PORT` | Servidor PostgreSQL | `localhost`, `5432` |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | Base y credenciales | `gestion_clientes`, `postgres`, *(su clave)* |
| `SEED_ADMIN_CORREO`, `SEED_ADMIN_PASSWORD` | Administradora que la API crea al arrancar | `yolanda.rivera@gestion.local`, *(su clave)* |
| `SEED_CONSULTA_CORREO`, `SEED_CONSULTA_PASSWORD` | Usuario de solo consulta | `consulta@gestion.local`, *(su clave)* |
| `SESSION_MINUTES` | Minutos de inactividad antes de que la sesión venza | `20` |
| `LOGIN_MAX_INTENTOS`, `LOGIN_MINUTOS_BLOQUEO` | Bloqueo por intentos fallidos | `5`, `5` |
| `CORS_ORIGENES` | Solo si Angular se sirve desde otro origen sin el proxy | *(vacío)* |

Las contraseñas de los usuarios se guardan con hash PBKDF2. Ninguna contraseña está en el
código, en los scripts SQL ni en la colección Postman.

## Pasos: base de datos, .NET y Angular

### 1. Base de datos (pgAdmin)

1. Query Tool sobre la base `postgres` → ejecutar `database/00_crear_base_datos.sql`.
2. Query Tool sobre `gestion_clientes` → ejecutar
   `database/SCRIPT_BASE_DATOS_GESTION_CLIENTES.sql`.
3. Comprobar: `SELECT * FROM fn_listar_clientes(NULL);` → 5 clientes.

### 2. API .NET (https://localhost:7182)

```powershell
copy .env.example .env      # y completar las contraseñas
dotnet dev-certs https --trust
dotnet run --project backend/GestionClientes.Api --launch-profile https
```

Comprobar `https://localhost:7182/api/salud` → `"Saludable"`. Al arrancar se crean los
usuarios `yolanda.rivera@gestion.local` (Administrador) y `consulta@gestion.local` (Consulta).
En Visual Studio: abrir `backend/GestionClientes.slnx`, perfil **https**, F5.

### 3. Angular (http://localhost:4200)

```powershell
cd frontend
npm install
npm start
```

`proxy.conf.json` envía `/api` a la API, así Angular y la API comparten origen y viajan las
cookies. Iniciar sesión con `yolanda.rivera@gestion.local` y la contraseña de
`SEED_ADMIN_PASSWORD`.

Para ver el `localStorage`: herramientas de desarrollo (F12) → **Application** →
**Local Storage** → `http://localhost:4200` → `gc_nombre_usuario`.

## Pruebas (.http, Postman, xUnit, Angular)

| Tipo | Cómo | Resultado |
|---|---|---|
| Archivo `.http` | `backend/GestionClientes.Api/GestionClientes.Api.http` (Visual Studio o VS Code REST Client) | manual |
| Postman | importar `postman/GestionClientes.postman_collection.json` y `..._environment.json` | 27 peticiones, 56 aserciones |
| xUnit | `dotnet test backend/GestionClientes.slnx` | 59 pruebas |
| Angular | `cd frontend; npx ng test --watch=false --browsers=ChromeHeadless` | 31 pruebas |

En Postman: escribir `adminPassword` y `consultaPassword` en el entorno (tipo *secret*),
desactivar *Settings → SSL certificate verification* (certificado de desarrollo) y
**Run collection**. Con Postman CLI:

```powershell
postman collection run postman/GestionClientes.postman_collection.json -e postman/GestionClientes.postman_environment.json --env-var "adminPassword=SU_CLAVE" --env-var "consultaPassword=SU_CLAVE" --insecure
```

Las pruebas xUnit levantan la API completa en memoria (cookies, CSRF, filtros) con
repositorios en memoria: no necesitan PostgreSQL.

## API

| Método | Ruta | Requiere | Respuestas |
|---|---|---|---|
| GET | `/api/salud` | — | 200, 503 |
| GET | `/api/auth/csrf` | — | 200 (cookie `XSRF-TOKEN`) |
| POST | `/api/auth/login` | CSRF | 200, 400, 401, 403, 429 |
| POST | `/api/auth/validar-sesion` | sesión + CSRF | 200, 400, 401, 403 |
| GET | `/api/auth/me` | sesión | 200, 401 |
| POST | `/api/auth/logout` | sesión + CSRF | 200, 401, 403 |
| GET | `/api/clientes?buscar=` | sesión | 200, 401 |
| POST | `/api/clientes` | Administrador + CSRF | 201, 400, 401, 403, 409 |

`POST /api/auth/validar-sesion`

```json
// Petición (nombre leído de localStorage)
{ "nombreUsuario": "Yolanda Rivera" }

// 200
{
  "valida": true,
  "usuario": { "id": 1, "nombre": "Yolanda Rivera", "correo": "yolanda.rivera@gestion.local", "rol": "Administrador" },
  "expiraUtc": "2026-12-06T21:20:00+00:00",
  "validadaUtc": "2026-12-06T21:00:00+00:00"
}
```

- Sin `nombreUsuario` (por ejemplo, si se borró el `localStorage`) responde 200 con el nombre,
  y Angular lo vuelve a guardar.
- Encabezado opcional `X-Validacion-Pasiva: 1`: valida sin extender el vencimiento (lo usan
  las verificaciones automáticas).
- Los errores usan `ProblemDetails` (`application/problem+json`).

Procedimientos almacenados (`database/02_procedimientos.sql`):

| Procedimiento | Uso |
|---|---|
| `fn_listar_clientes(buscar)` | Seleccionar clientes |
| `sp_insertar_cliente(...)` | Crear cliente |
| `fn_usuario_por_correo(correo)` | Leer el usuario al iniciar sesión |
| `sp_registrar_login_fallido` / `sp_registrar_login_exitoso` | Intentos y bloqueo |
| `sp_crear_usuario_si_no_existe` | Usuarios iniciales desde `.env` |
| `sp_crear_sesion(hash, usuario, minutos)` | Registrar la sesión al iniciar sesión |
| `fn_validar_sesion(hash, minutos, extender)` | Validar la sesión en cada petición |
| `sp_cerrar_sesion(hash)` | Cerrar la sesión (logout o nombre alterado) |
