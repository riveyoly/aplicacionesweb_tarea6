using System.ComponentModel.DataAnnotations;

namespace GestionClientes.Api.Models;

/// <summary>Sesión vigente según fn_validar_sesion: usuario actual y nuevo vencimiento.</summary>
public sealed record SesionValidada(UsuarioSesion Usuario, DateTimeOffset ExpiraUtc);

/// <summary>
/// Cuerpo de POST /api/auth/validar-sesion. Angular envía el nombre que
/// guardó en localStorage para que el servidor confirme que corresponde
/// al usuario de la sesión.
/// </summary>
public sealed class ValidarSesionRequest
{
    [StringLength(100, ErrorMessage = "El nombre admite máximo 100 caracteres.")]
    public string? NombreUsuario { get; set; }
}

/// <summary>Respuesta de POST /api/auth/validar-sesion.</summary>
public sealed record ValidarSesionResponse(
    bool Valida,
    UsuarioSesion Usuario,
    DateTimeOffset ExpiraUtc,
    DateTimeOffset ValidadaUtc);
