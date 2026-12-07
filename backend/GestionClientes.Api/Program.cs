using DotNetEnv;
using GestionClientes.Api.Configuration;
using GestionClientes.Api.Models;
using GestionClientes.Api.Repositories;
using GestionClientes.Api.Security;
using GestionClientes.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Npgsql;

// Carga el archivo .env (si existe) sin pisar variables de entorno ya definidas.
// Así ninguna contraseña está escrita en el código.
Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

// ---------- Configuración ----------
builder.Services.AddOptions<SeguridadOptions>()
    .Bind(builder.Configuration.GetSection(SeguridadOptions.Seccion))
    .PostConfigure<IConfiguration>((opciones, config) => opciones.AplicarVariablesEntorno(config));

// ---------- Capa de datos (procedimientos almacenados con Npgsql) ----------
builder.Services.AddSingleton(sp =>
    NpgsqlDataSource.Create(ConfiguracionBaseDatos.CadenaConexion(sp.GetRequiredService<IConfiguration>())));
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<ISesionRepository, SesionRepository>();

// ---------- Capa de negocio ----------
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ISesionService, SesionService>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton(TimeProvider.System);

// ---------- Sesión con cookie segura ----------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opciones =>
    {
        opciones.Cookie.Name = "YolandaSesion";
        opciones.Cookie.HttpOnly = true;                          // JavaScript no puede leerla
        opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always; // solo viaja por HTTPS (o localhost)
        opciones.Cookie.SameSite = SameSiteMode.Strict;           // no se envía desde otros sitios
        opciones.Cookie.Path = "/";
        opciones.SlidingExpiration = true;

        // En cada petición se valida la sesión DESDE EL BACKEND: el sid de la cookie
        // debe existir en la tabla sesiones, sin cerrar ni vencer (fn_validar_sesion).
        // Si es válida, los datos del usuario se toman de la base (no de la cookie).
        opciones.Events.OnValidatePrincipal = async contexto =>
        {
            var sesiones = contexto.HttpContext.RequestServices.GetRequiredService<ISesionService>();
            var sid = SesionUsuario.Sid(contexto.Principal!);
            // Las verificaciones automáticas de Angular (encabezado X-Validacion-Pasiva: 1)
            // no son actividad del usuario: no extienden el vencimiento de la sesión.
            var pasiva = contexto.Request.Headers[SesionUsuario.EncabezadoValidacionPasiva] == "1";
            var sesion = await sesiones.ValidarAsync(sid, extender: !pasiva, contexto.HttpContext.RequestAborted);
            if (sesion is null)
            {
                contexto.RejectPrincipal();
                await contexto.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            contexto.HttpContext.Items[SesionUsuario.ClaveSesionValidada] = sesion;
            if (sesion.Usuario != SesionUsuario.Desde(contexto.Principal!))
            {
                // El nombre o el rol cambió en la base: se actualiza la cookie.
                contexto.ReplacePrincipal(SesionUsuario.CrearPrincipal(sesion.Usuario, sid!));
                contexto.ShouldRenew = true;
            }
        };

        // Una API no redirige a una página de login: responde 401 / 403.
        opciones.Events.OnRedirectToLogin = contexto => Problemas.EscribirAsync(contexto.HttpContext,
            StatusCodes.Status401Unauthorized, "Sesión no válida o expirada", "Inicie sesión para continuar.");
        opciones.Events.OnRedirectToAccessDenied = contexto => Problemas.EscribirAsync(contexto.HttpContext,
            StatusCodes.Status403Forbidden, "Acceso denegado", "Su rol no tiene permiso para esta acción.");
    });

// La duración de la sesión se toma de la configuración ya resuelta (.env).
builder.Services.AddOptions<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme)
    .Configure<IOptions<SeguridadOptions>>((cookie, seguridad) =>
        cookie.ExpireTimeSpan = TimeSpan.FromMinutes(seguridad.Value.MinutosSesion));

builder.Services.AddAuthorization();

// ---------- Protección CSRF / XSRF ----------
builder.Services.AddAntiforgery(opciones =>
{
    opciones.HeaderName = Csrf.NombreEncabezado;
    opciones.Cookie.Name = Csrf.NombreCookieAntiforgery;
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opciones.Cookie.SameSite = SameSiteMode.Strict;
});

// CORS solo si Angular se sirve desde otro origen sin proxy (CORS_ORIGENES en .env).
var origenes = (builder.Configuration["CORS_ORIGENES"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(opciones => opciones.AddDefaultPolicy(politica =>
    politica.WithOrigins(origenes).AllowCredentials().AllowAnyHeader().WithMethods("GET", "POST")));

// ---------- Controladores y errores ----------
builder.Services.AddControllers(opciones => opciones.Filters.Add<ValidarCsrfFilter>())
    .ConfigureApiBehaviorOptions(opciones =>
    {
        // 400 con formato ValidationProblemDetails y título en español
        opciones.InvalidModelStateResponseFactory = contexto =>
        {
            var problema = new ValidationProblemDetails(contexto.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Datos inválidos",
                Detail = "Revise los campos marcados."
            };
            var resultado = new BadRequestObjectResult(problema);
            resultado.ContentTypes.Add("application/problem+json");
            return resultado;
        };
    });

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

await app.SembrarUsuariosAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();

// Las respuestas de la API no se guardan en caché: tras cerrar sesión,
// el botón "Atrás" del navegador no muestra datos protegidos.
app.Use(async (contexto, siguiente) =>
{
    contexto.Response.OnStarting(() =>
    {
        contexto.Response.Headers.CacheControl = "no-store";
        contexto.Response.Headers.XContentTypeOptions = "nosniff";
        return Task.CompletedTask;
    });
    await siguiente();
});

if (origenes.Length > 0) app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // /openapi/v1.json
}

// Estado de la API y de la base de datos (sin sesión)
app.MapGet("/api/salud", async (NpgsqlDataSource baseDatos, CancellationToken ct) =>
{
    try
    {
        await using var conexion = await baseDatos.OpenConnectionAsync(ct);
        return Results.Ok(new { estado = "Saludable", baseDatos = "Conectada" });
    }
    catch (Exception ex) when (ex is NpgsqlException or System.Net.Sockets.SocketException or TimeoutException)
    {
        return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Base de datos no disponible", detail: "PostgreSQL no responde.");
    }
}).AllowAnonymous();

app.MapControllers();

app.Run();

/// <summary>Visible para las pruebas de integración (WebApplicationFactory).</summary>
public partial class Program;
