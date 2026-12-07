using Microsoft.AspNetCore.Antiforgery;

namespace GestionClientes.Api.Security;

/// <summary>
/// Protección CSRF/XSRF con el patrón "double submit" de ASP.NET Core Antiforgery:
///  1. Cookie "YolandaAntiforgery" (HttpOnly): token secreto que valida el servidor.
///  2. Cookie "XSRF-TOKEN" (legible por JavaScript): Angular la lee y la reenvía
///     en el encabezado "X-XSRF-TOKEN" en cada POST.
/// Un sitio ajeno no puede leer la cookie, así que no puede armar el encabezado.
/// </summary>
public static class Csrf
{
    public const string NombreCookie = "XSRF-TOKEN";
    public const string NombreEncabezado = "X-XSRF-TOKEN";
    public const string NombreCookieAntiforgery = "YolandaAntiforgery";

    /// <summary>
    /// Genera un token para el usuario actual (HttpContext.User) y lo deja en la
    /// cookie XSRF-TOKEN. Se llama al abrir la app, después del login y del logout
    /// (el token queda ligado a la identidad, por eso se regenera).
    /// </summary>
    public static void EmitirToken(HttpContext contexto, IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(contexto);
        contexto.Response.Cookies.Append(NombreCookie, tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,          // Angular debe poder leerla
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true
        });
    }
}
