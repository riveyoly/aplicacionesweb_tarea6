using GestionClientes.Api.Models;

namespace GestionClientes.Api.Repositories;

public interface IUsuarioRepository
{
    /// <summary>fn_usuario_por_correo</summary>
    Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct = default);

    /// <summary>sp_registrar_login_fallido</summary>
    Task<ResultadoIntentoFallido> RegistrarFalloAsync(int usuarioId, int maximo, int minutosBloqueo, CancellationToken ct = default);

    /// <summary>sp_registrar_login_exitoso</summary>
    Task RegistrarExitoAsync(int usuarioId, CancellationToken ct = default);

    /// <summary>sp_crear_usuario_si_no_existe</summary>
    Task CrearSiNoExisteAsync(string nombre, string correo, string contrasenaHash, string rol, CancellationToken ct = default);
}
