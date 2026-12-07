using System.ComponentModel.DataAnnotations;

namespace GestionClientes.Api.Models;

/// <summary>Usuario tal como lo devuelve fn_usuario_por_correo.</summary>
public sealed record Usuario(
    int Id,
    string Nombre,
    string Correo,
    string ContrasenaHash,
    string Rol,
    bool Activo,
    int IntentosFallidos,
    DateTimeOffset? BloqueadoHasta);

/// <summary>Resultado de sp_registrar_login_fallido.</summary>
public sealed record ResultadoIntentoFallido(int Intentos, DateTimeOffset? BloqueadoHasta);

/// <summary>Datos públicos del usuario que se guardan en la sesión.</summary>
public sealed record UsuarioSesion(int Id, string Nombre, string Correo, string Rol);

/// <summary>Respuesta de /api/auth/login y /api/auth/me.</summary>
public sealed record SesionResponse(UsuarioSesion Usuario, DateTimeOffset? ExpiraUtc);

public sealed class LoginRequest
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(120, ErrorMessage = "El correo admite máximo 120 caracteres.")]
    public string? Correo { get; set; }

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(100, ErrorMessage = "La contraseña admite máximo 100 caracteres.")]
    public string? Contrasena { get; set; }
}

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Consulta = "Consulta";
}
