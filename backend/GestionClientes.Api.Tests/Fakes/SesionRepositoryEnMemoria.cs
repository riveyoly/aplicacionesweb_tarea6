using GestionClientes.Api.Models;
using GestionClientes.Api.Repositories;

namespace GestionClientes.Api.Tests.Fakes;

/// <summary>Imita a la tabla sesiones y a sus procedimientos (crear, validar, cerrar).</summary>
public sealed class SesionRepositoryEnMemoria(UsuarioRepositoryEnMemoria usuarios, TimeProvider? reloj = null) : ISesionRepository
{
    private sealed record Fila(int UsuarioId, DateTimeOffset Expira, bool Cerrada);

    private readonly Dictionary<string, Fila> _sesiones = [];
    private readonly Lock _bloqueo = new();
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;

    public int Total { get { lock (_bloqueo) return _sesiones.Count; } }
    public bool ContieneHash(string hash) { lock (_bloqueo) return _sesiones.ContainsKey(hash); }
    public bool EstaCerrada(string hash) { lock (_bloqueo) return _sesiones.TryGetValue(hash, out var f) && f.Cerrada; }

    public Task<DateTimeOffset> CrearAsync(string sidHash, int usuarioId, int minutos, CancellationToken ct = default)
    {
        var expira = _reloj.GetUtcNow().AddMinutes(minutos);
        lock (_bloqueo) _sesiones[sidHash] = new Fila(usuarioId, expira, false);
        return Task.FromResult(expira);
    }

    public Task<SesionValidada?> ValidarAsync(string sidHash, int minutos, bool extender, CancellationToken ct = default)
    {
        lock (_bloqueo)
        {
            var ahora = _reloj.GetUtcNow();
            if (!_sesiones.TryGetValue(sidHash, out var fila) || fila.Cerrada || fila.Expira <= ahora)
                return Task.FromResult<SesionValidada?>(null);

            var usuario = usuarios.LeerPorId(fila.UsuarioId);
            if (usuario is null || !usuario.Activo) return Task.FromResult<SesionValidada?>(null);

            var expira = extender ? ahora.AddMinutes(minutos) : fila.Expira;
            _sesiones[sidHash] = fila with { Expira = expira };
            return Task.FromResult<SesionValidada?>(new SesionValidada(
                new UsuarioSesion(usuario.Id, usuario.Nombre, usuario.Correo, usuario.Rol), expira));
        }
    }

    public Task CerrarAsync(string sidHash, CancellationToken ct = default)
    {
        lock (_bloqueo)
        {
            if (_sesiones.TryGetValue(sidHash, out var fila)) _sesiones[sidHash] = fila with { Cerrada = true };
        }
        return Task.CompletedTask;
    }
}
