using System.Security.Cryptography;
using System.Text;
using GestionClientes.Api.Configuration;
using GestionClientes.Api.Models;
using GestionClientes.Api.Repositories;
using Microsoft.Extensions.Options;

namespace GestionClientes.Api.Services;

/// <summary>
/// Sesiones del lado del servidor.
/// - El sid es un valor aleatorio de 256 bits. Viaja cifrado dentro de la
///   cookie HttpOnly "YolandaSesion".
/// - En PostgreSQL solo se guarda su hash SHA-256: aunque alguien lea la
///   tabla sesiones, no puede reconstruir una cookie válida.
/// - Cada petición del usuario extiende el vencimiento (expiración por
///   inactividad); las verificaciones automáticas de la app no lo extienden.
/// </summary>
public sealed class SesionService(
    ISesionRepository repositorio,
    IOptions<SeguridadOptions> opciones,
    ILogger<SesionService> logger) : ISesionService
{
    private int Minutos => opciones.Value.MinutosSesion;

    public async Task<(string Sid, DateTimeOffset ExpiraUtc)> CrearAsync(int usuarioId, CancellationToken ct = default)
    {
        var sid = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expira = await repositorio.CrearAsync(Hash(sid), usuarioId, Minutos, ct);
        logger.LogInformation("Sesión creada para el usuario {Id}.", usuarioId);
        return (sid, expira);
    }

    public Task<SesionValidada?> ValidarAsync(string? sid, bool extender = true, CancellationToken ct = default) =>
        string.IsNullOrWhiteSpace(sid)
            ? Task.FromResult<SesionValidada?>(null)
            : repositorio.ValidarAsync(Hash(sid), Minutos, extender, ct);

    public async Task CerrarAsync(string? sid, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sid)) return;
        await repositorio.CerrarAsync(Hash(sid), ct);
    }

    /// <summary>SHA-256 en hexadecimal (64 caracteres), como la columna sid_hash.</summary>
    internal static string Hash(string sid) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sid))).ToLowerInvariant();
}
