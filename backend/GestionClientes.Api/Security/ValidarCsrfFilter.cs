using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GestionClientes.Api.Security;

/// <summary>
/// Filtro global: toda petición que cambia datos (POST, PUT, PATCH, DELETE)
/// debe traer un token CSRF válido. Si falta o no coincide responde 403.
/// Corre después de la autenticación, así que una petición sin sesión
/// recibe primero 401.
/// </summary>
public sealed class ValidarCsrfFilter(IAntiforgery antiforgery, ILogger<ValidarCsrfFilter> logger) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        var metodo = contexto.HttpContext.Request.Method;
        if (HttpMethods.IsGet(metodo) || HttpMethods.IsHead(metodo) ||
            HttpMethods.IsOptions(metodo) || HttpMethods.IsTrace(metodo))
        {
            return;
        }

        try
        {
            await antiforgery.ValidateRequestAsync(contexto.HttpContext);
        }
        catch (AntiforgeryValidationException ex)
        {
            logger.LogWarning("Token CSRF rechazado en {Ruta}: {Motivo}", contexto.HttpContext.Request.Path, ex.Message);
            contexto.Result = Problemas.Crear(
                StatusCodes.Status403Forbidden,
                "Token CSRF inválido o ausente",
                "La solicitud no trae un token XSRF válido. Recargue la página e intente de nuevo.");
        }
    }
}
