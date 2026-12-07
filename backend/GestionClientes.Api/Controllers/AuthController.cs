using GestionClientes.Api.Models;
using GestionClientes.Api.Security;
using GestionClientes.Api.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionClientes.Api.Controllers;

/// <summary>Inicio, validación y cierre de sesión con cookie segura.</summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService auth,
    ISesionService sesiones,
    IAntiforgery antiforgery,
    TimeProvider reloj) : ControllerBase
{
    private const string Esquema = CookieAuthenticationDefaults.AuthenticationScheme;

    /// <summary>Entrega el token CSRF en la cookie XSRF-TOKEN. Angular lo pide al arrancar.</summary>
    [HttpGet("csrf")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Csrf()
    {
        Security.Csrf.EmitirToken(HttpContext, antiforgery);
        return Ok(new { mensaje = "Token CSRF emitido." });
    }

    /// <summary>
    /// 200 sesión creada | 400 datos inválidos | 401 credenciales incorrectas |
    /// 403 sin token CSRF | 429 cuenta bloqueada.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(LoginRequest solicitud, CancellationToken ct)
    {
        var resultado = await auth.IniciarSesionAsync(solicitud.Correo!, solicitud.Contrasena!, ct);

        if (resultado.Estado == EstadoLogin.Bloqueado)
        {
            var segundos = resultado.SegundosBloqueo ?? 60;
            var minutos = (int)Math.Ceiling(segundos / 60.0);
            Response.Headers.RetryAfter = segundos.ToString();
            return Problemas.Crear(StatusCodes.Status429TooManyRequests,
                "Cuenta bloqueada temporalmente",
                $"Demasiados intentos fallidos. Intente de nuevo en {minutos} minuto(s).",
                new Dictionary<string, object?> { ["segundosEspera"] = segundos });
        }

        if (resultado.Estado == EstadoLogin.CredencialesInvalidas)
        {
            var detalle = resultado.IntentosRestantes is { } restantes
                ? $"Le quedan {restantes} intento(s) antes de que la cuenta se bloquee."
                : "Verifique sus datos e intente de nuevo.";
            return Problemas.Crear(StatusCodes.Status401Unauthorized,
                "Correo o contraseña incorrectos", detalle,
                new Dictionary<string, object?> { ["intentosRestantes"] = resultado.IntentosRestantes });
        }

        // Regeneración de sesión: se cierra en la base la sesión anterior de este
        // navegador (si había una) y se crea otra con un identificador (sid) nuevo.
        await sesiones.CerrarAsync(SesionUsuario.Sid(User), ct);
        await HttpContext.SignOutAsync(Esquema);

        var (sid, expira) = await sesiones.CrearAsync(resultado.Usuario!.Id, ct);
        var principal = SesionUsuario.CrearPrincipal(resultado.Usuario, sid);
        await HttpContext.SignInAsync(Esquema, principal,
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });

        // El token CSRF queda ligado al usuario: se emite uno nuevo para la sesión nueva.
        HttpContext.User = principal;
        Security.Csrf.EmitirToken(HttpContext, antiforgery);

        return Ok(new SesionResponse(resultado.Usuario, expira));
    }

    /// <summary>
    /// Valida la sesión desde el backend. Angular envía el nombre que guardó en
    /// localStorage; el servidor confirma que la sesión de la cookie sigue vigente
    /// en la base de datos y que ese nombre corresponde a su usuario.
    /// 200 válida | 400 datos inválidos | 401 sin sesión o vencida |
    /// 403 sin token CSRF o el nombre no corresponde (la sesión se cierra).
    /// </summary>
    [HttpPost("validar-sesion")]
    [Authorize]
    [ProducesResponseType<ValidarSesionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ValidarSesion(ValidarSesionRequest solicitud, CancellationToken ct)
    {
        // OnValidatePrincipal ya consultó fn_validar_sesion en esta misma petición.
        if (HttpContext.Items[SesionUsuario.ClaveSesionValidada] is not SesionValidada sesion)
        {
            return Problemas.Crear(StatusCodes.Status401Unauthorized,
                "Sesión no válida o expirada", "Inicie sesión para continuar.");
        }

        var nombreGuardado = solicitud.NombreUsuario?.Trim();
        if (!string.IsNullOrEmpty(nombreGuardado) &&
            !string.Equals(nombreGuardado, sesion.Usuario.Nombre, StringComparison.Ordinal))
        {
            // El dato del navegador fue alterado o pertenece a otra cuenta:
            // por seguridad se cierra la sesión.
            await sesiones.CerrarAsync(SesionUsuario.Sid(User), ct);
            await HttpContext.SignOutAsync(Esquema);
            return Problemas.Crear(StatusCodes.Status403Forbidden,
                "La sesión no corresponde al usuario guardado",
                "El nombre guardado en este navegador no coincide con la sesión. Inicie sesión de nuevo.");
        }

        return Ok(new ValidarSesionResponse(true, sesion.Usuario, sesion.ExpiraUtc, reloj.GetUtcNow()));
    }

    /// <summary>Cierra la sesión: la marca como cerrada en la base y elimina la cookie.</summary>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await sesiones.CerrarAsync(SesionUsuario.Sid(User), ct);
        await HttpContext.SignOutAsync(Esquema);

        HttpContext.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity());
        Security.Csrf.EmitirToken(HttpContext, antiforgery);

        return Ok(new { mensaje = "Sesión cerrada." });
    }

    /// <summary>Datos del usuario de la sesión actual. 401 si no hay sesión o expiró.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<SesionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public ActionResult<SesionResponse> Me()
    {
        var sesion = HttpContext.Items[SesionUsuario.ClaveSesionValidada] as SesionValidada;
        return Ok(new SesionResponse(sesion?.Usuario ?? SesionUsuario.Desde(User), sesion?.ExpiraUtc));
    }
}
