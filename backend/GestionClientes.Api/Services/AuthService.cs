using GestionClientes.Api.Configuration;
using GestionClientes.Api.Models;
using GestionClientes.Api.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GestionClientes.Api.Services;

/// <summary>
/// Verifica las credenciales y aplica el bloqueo por intentos fallidos.
/// No sabe nada de HTTP ni de cookies: eso lo hace AuthController.
/// </summary>
public sealed class AuthService(
    IUsuarioRepository usuarios,
    IPasswordHasher<Usuario> hasher,
    IOptions<SeguridadOptions> opciones,
    TimeProvider reloj,
    ILogger<AuthService> logger) : IAuthService
{
    // Hash de relleno: si el correo no existe igual se calcula un hash,
    // así la respuesta tarda lo mismo y no revela qué correos existen.
    private static readonly Lazy<string> HashRelleno =
        new(() => new PasswordHasher<Usuario>().HashPassword(null!, Guid.NewGuid().ToString()));

    public async Task<ResultadoLogin> IniciarSesionAsync(string correo, string contrasena, CancellationToken ct = default)
    {
        var config = opciones.Value;
        var usuario = await usuarios.ObtenerPorCorreoAsync(correo.Trim().ToLowerInvariant(), ct);

        if (usuario is null || !usuario.Activo)
        {
            hasher.VerifyHashedPassword(null!, HashRelleno.Value, contrasena);
            logger.LogWarning("Intento de inicio de sesión con un correo no registrado o inactivo.");
            return new ResultadoLogin(EstadoLogin.CredencialesInvalidas);
        }

        var ahora = reloj.GetUtcNow();
        if (usuario.BloqueadoHasta is { } hasta && hasta > ahora)
        {
            return Bloqueado(hasta, ahora);
        }

        var verificacion = hasher.VerifyHashedPassword(usuario, usuario.ContrasenaHash, contrasena);
        if (verificacion == PasswordVerificationResult.Failed)
        {
            var fallo = await usuarios.RegistrarFalloAsync(usuario.Id, config.MaxIntentosLogin, config.MinutosBloqueo, ct);
            if (fallo.BloqueadoHasta is { } bloqueo)
            {
                logger.LogWarning("Usuario {Id} bloqueado por {Minutos} minutos.", usuario.Id, config.MinutosBloqueo);
                return Bloqueado(bloqueo, ahora);
            }

            var restantes = Math.Max(config.MaxIntentosLogin - fallo.Intentos, 0);
            return new ResultadoLogin(EstadoLogin.CredencialesInvalidas, IntentosRestantes: restantes);
        }

        await usuarios.RegistrarExitoAsync(usuario.Id, ct);
        logger.LogInformation("Usuario {Id} inició sesión.", usuario.Id);
        return new ResultadoLogin(
            EstadoLogin.Exitoso,
            new UsuarioSesion(usuario.Id, usuario.Nombre, usuario.Correo, usuario.Rol));
    }

    private static ResultadoLogin Bloqueado(DateTimeOffset hasta, DateTimeOffset ahora)
    {
        var segundos = (int)Math.Ceiling((hasta - ahora).TotalSeconds);
        return new ResultadoLogin(EstadoLogin.Bloqueado, SegundosBloqueo: Math.Max(segundos, 1));
    }
}
