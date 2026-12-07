using GestionClientes.Api.Models;

namespace GestionClientes.Api.Services;

public interface IAuthService
{
    Task<ResultadoLogin> IniciarSesionAsync(string correo, string contrasena, CancellationToken ct = default);
}

public enum EstadoLogin
{
    Exitoso,
    CredencialesInvalidas,
    Bloqueado
}

/// <summary>
/// Resultado del inicio de sesión. Si falla se informa cuántos intentos
/// quedan; si la cuenta está bloqueada, cuántos segundos faltan.
/// </summary>
public sealed record ResultadoLogin(
    EstadoLogin Estado,
    UsuarioSesion? Usuario = null,
    int? IntentosRestantes = null,
    int? SegundosBloqueo = null);
