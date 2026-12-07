using System.Net.Http.Json;

namespace GestionClientes.Api.Tests;

internal static class Utilidades
{
    /// <summary>Lee el valor de una cookie del encabezado Set-Cookie.</summary>
    public static string? Cookie(HttpResponseMessage respuesta, string nombre) =>
        EncabezadoCookie(respuesta, nombre)?.Split(';')[0][(nombre.Length + 1)..];

    /// <summary>Encabezado Set-Cookie completo (con sus atributos) de una cookie.</summary>
    public static string? EncabezadoCookie(HttpResponseMessage respuesta, string nombre) =>
        respuesta.Headers.TryGetValues("Set-Cookie", out var valores)
            ? valores.LastOrDefault(v => v.StartsWith(nombre + "=", StringComparison.Ordinal))
            : null;

    /// <summary>Pide el token CSRF y lo devuelve (la cookie queda en el navegador).</summary>
    public static async Task<string> ObtenerXsrfAsync(HttpClient navegador)
    {
        var respuesta = await navegador.GetAsync("/api/auth/csrf");
        respuesta.EnsureSuccessStatusCode();
        return Cookie(respuesta, "XSRF-TOKEN")!;
    }

    public static Task<HttpResponseMessage> PostAsync(HttpClient navegador, string url, object? cuerpo, string? xsrf)
    {
        var solicitud = new HttpRequestMessage(HttpMethod.Post, url);
        if (cuerpo is not null) solicitud.Content = JsonContent.Create(cuerpo);
        if (xsrf is not null) solicitud.Headers.Add("X-XSRF-TOKEN", xsrf);
        return navegador.SendAsync(solicitud);
    }

    /// <summary>Login completo: pide CSRF, inicia sesión y devuelve el token CSRF nuevo.</summary>
    public static async Task<(HttpResponseMessage Respuesta, string XsrfNuevo)> LoginAsync(
        HttpClient navegador, string correo, string clave)
    {
        var xsrf = await ObtenerXsrfAsync(navegador);
        var respuesta = await PostAsync(navegador, "/api/auth/login", new { correo, contrasena = clave }, xsrf);
        return (respuesta, Cookie(respuesta, "XSRF-TOKEN") ?? xsrf);
    }
}
