using System.Security.Claims;
using GestionClientes.Api.Models;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace GestionClientes.Api.Security;

/// <summary>Convierte el usuario en claims para la sesión y viceversa.</summary>
public static class SesionUsuario
{
    /// <summary>Claim con el identificador de sesión (sid).</summary>
    public const string ClaimSid = "sid";

    /// <summary>Clave de HttpContext.Items donde queda la sesión ya validada en esta petición.</summary>
    public const string ClaveSesionValidada = "SesionValidada";

    /// <summary>Encabezado de las verificaciones automáticas (no extienden la sesión).</summary>
    public const string EncabezadoValidacionPasiva = "X-Validacion-Pasiva";

    public static ClaimsPrincipal CrearPrincipal(UsuarioSesion usuario, string sid)
    {
        var identidad = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Email, usuario.Correo),
            new Claim(ClaimTypes.Role, usuario.Rol),
            new Claim(ClaimSid, sid)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identidad);
    }

    public static string? Sid(ClaimsPrincipal principal) => principal.FindFirstValue(ClaimSid);

    public static UsuarioSesion Desde(ClaimsPrincipal principal) => new(
        Id: int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"),
        Nombre: principal.FindFirstValue(ClaimTypes.Name) ?? "",
        Correo: principal.FindFirstValue(ClaimTypes.Email) ?? "",
        Rol: principal.FindFirstValue(ClaimTypes.Role) ?? "");
}
