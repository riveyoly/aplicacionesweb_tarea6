using GestionClientes.Api.Repositories;
using GestionClientes.Api.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GestionClientes.Api.Tests;

/// <summary>
/// Levanta la API completa en memoria (cookies, CSRF, filtros, controladores)
/// reemplazando solo los repositorios por versiones en memoria: no se necesita
/// PostgreSQL para correr las pruebas.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string CorreoAdmin = "admin.pruebas@gestion.local";
    public const string CorreoConsulta = "consulta.pruebas@gestion.local";

    // Contraseñas aleatorias en cada ejecución (no hay credenciales en el código).
    public static readonly string ClaveAdmin = $"Adm-{Guid.NewGuid():N}";
    public static readonly string ClaveConsulta = $"Con-{Guid.NewGuid():N}";

    public ClienteRepositoryEnMemoria Clientes { get; } = new();
    public UsuarioRepositoryEnMemoria Usuarios { get; } = new();
    public SesionRepositoryEnMemoria Sesiones { get; }

    public ApiFactory() => Sesiones = new SesionRepositoryEnMemoria(Usuarios);

    static ApiFactory()
    {
        // Variables de entorno: tienen prioridad sobre un .env local (DotNetEnv NoClobber).
        Environment.SetEnvironmentVariable("SEED_ADMIN_CORREO", CorreoAdmin);
        Environment.SetEnvironmentVariable("SEED_ADMIN_PASSWORD", ClaveAdmin);
        Environment.SetEnvironmentVariable("SEED_CONSULTA_CORREO", CorreoConsulta);
        Environment.SetEnvironmentVariable("SEED_CONSULTA_PASSWORD", ClaveConsulta);
        Environment.SetEnvironmentVariable("LOGIN_MAX_INTENTOS", "5");
        Environment.SetEnvironmentVariable("CORS_ORIGENES", "");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<IClienteRepository>();
            servicios.RemoveAll<IUsuarioRepository>();
            servicios.RemoveAll<ISesionRepository>();
            servicios.AddSingleton<IClienteRepository>(Clientes);
            servicios.AddSingleton<IUsuarioRepository>(Usuarios);
            servicios.AddSingleton<ISesionRepository>(Sesiones);
        });
    }

    /// <summary>Cliente HTTPS que guarda cookies, como un navegador.</summary>
    public HttpClient CrearNavegador() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = true,
        AllowAutoRedirect = false
    });

    /// <summary>Cliente que NO guarda cookies (para enviar cookies a mano).</summary>
    public HttpClient CrearSinCookies() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = false,
        AllowAutoRedirect = false
    });
}
