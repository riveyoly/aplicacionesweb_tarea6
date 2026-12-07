using GestionClientes.Api.Models;
using GestionClientes.Api.Security;
using GestionClientes.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionClientes.Api.Controllers;

/// <summary>Seleccionar e insertar clientes. Exige sesión iniciada.</summary>
[ApiController]
[Route("api/clientes")]
[Authorize]
public sealed class ClientesController(IClienteService servicio) : ControllerBase
{
    /// <summary>Lista los clientes (procedimiento fn_listar_clientes). 200 | 401.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<Cliente>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<Cliente>>> Listar([FromQuery] string? buscar, CancellationToken ct)
    {
        return Ok(await servicio.ListarAsync(buscar, ct));
    }

    /// <summary>
    /// Crea un cliente (procedimiento sp_insertar_cliente). Solo Administrador.
    /// 201 | 400 | 401 | 403 (rol o CSRF) | 409 (cédula o correo repetidos).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType<Cliente>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear([FromBody] NuevoClienteRequest solicitud, CancellationToken ct)
    {
        var resultado = await servicio.CrearAsync(solicitud, ct);

        if (resultado.Errores is not null)
        {
            var problema = new ValidationProblemDetails(resultado.Errores)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Datos inválidos",
                Detail = "Revise los campos marcados."
            };
            return BadRequest(problema);
        }

        if (resultado.MensajeConflicto is not null)
        {
            return Problemas.Crear(StatusCodes.Status409Conflict, "Cliente duplicado", resultado.MensajeConflicto,
                new Dictionary<string, object?>
                {
                    ["errors"] = new Dictionary<string, string[]> { [resultado.CampoConflicto ?? ""] = [resultado.MensajeConflicto] }
                });
        }

        var cliente = resultado.Cliente!;
        return Created($"/api/clientes?buscar={cliente.Cedula}", cliente);
    }
}
