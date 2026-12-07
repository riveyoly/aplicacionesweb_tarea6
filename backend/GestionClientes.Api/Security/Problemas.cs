using Microsoft.AspNetCore.Mvc;

namespace GestionClientes.Api.Security;

/// <summary>Crea respuestas de error con el formato estándar ProblemDetails (RFC 9457).</summary>
public static class Problemas
{
    public static ObjectResult Crear(int estado, string titulo, string? detalle = null,
        IDictionary<string, object?>? extensiones = null)
    {
        var problema = new ProblemDetails { Status = estado, Title = titulo, Detail = detalle };
        if (extensiones is not null)
        {
            foreach (var (clave, valor) in extensiones) problema.Extensions[clave] = valor;
        }

        var resultado = new ObjectResult(problema) { StatusCode = estado };
        resultado.ContentTypes.Add("application/problem+json");
        return resultado;
    }

    /// <summary>Escribe un ProblemDetails directamente (para eventos fuera de MVC).</summary>
    public static Task EscribirAsync(HttpContext contexto, int estado, string titulo, string detalle) =>
        Results.Problem(statusCode: estado, title: titulo, detail: detalle).ExecuteAsync(contexto);
}
