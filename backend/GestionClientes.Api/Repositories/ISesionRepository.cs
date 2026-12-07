using GestionClientes.Api.Models;

namespace GestionClientes.Api.Repositories;

/// <summary>Sesiones guardadas en PostgreSQL (tabla sesiones).</summary>
public interface ISesionRepository
{
    /// <summary>sp_crear_sesion: registra la sesión y devuelve su vencimiento.</summary>
    Task<DateTimeOffset> CrearAsync(string sidHash, int usuarioId, int minutos, CancellationToken ct = default);

    /// <summary>
    /// fn_validar_sesion: null si la sesión no existe, se cerró o venció.
    /// extender = false: verificación automática, no cuenta como actividad.
    /// </summary>
    Task<SesionValidada?> ValidarAsync(string sidHash, int minutos, bool extender, CancellationToken ct = default);

    /// <summary>sp_cerrar_sesion</summary>
    Task CerrarAsync(string sidHash, CancellationToken ct = default);
}
