using GestionClientes.Api.Models;

namespace GestionClientes.Api.Services;

/// <summary>Crea, valida y cierra las sesiones guardadas en la base de datos.</summary>
public interface ISesionService
{
    /// <summary>Crea una sesión nueva y devuelve su identificador (sid) y vencimiento.</summary>
    Task<(string Sid, DateTimeOffset ExpiraUtc)> CrearAsync(int usuarioId, CancellationToken ct = default);

    /// <summary>
    /// Valida el sid contra la base de datos. null = sesión inválida o vencida.
    /// extender = false para las verificaciones automáticas (no son actividad del usuario).
    /// </summary>
    Task<SesionValidada?> ValidarAsync(string? sid, bool extender = true, CancellationToken ct = default);

    Task CerrarAsync(string? sid, CancellationToken ct = default);
}
