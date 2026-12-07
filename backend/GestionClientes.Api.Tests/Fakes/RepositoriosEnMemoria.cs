using GestionClientes.Api.Models;
using GestionClientes.Api.Repositories;

namespace GestionClientes.Api.Tests.Fakes;

/// <summary>Repositorio de clientes en memoria: imita a los procedimientos almacenados.</summary>
public sealed class ClienteRepositoryEnMemoria : IClienteRepository
{
    private readonly List<Cliente> _clientes = [];
    private readonly Lock _bloqueo = new();
    private int _siguienteId = 1;

    public Task<IReadOnlyList<Cliente>> ListarAsync(string? buscar, CancellationToken ct = default)
    {
        lock (_bloqueo)
        {
            IEnumerable<Cliente> consulta = _clientes;
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                consulta = consulta.Where(c =>
                    c.Nombres.Contains(buscar, StringComparison.OrdinalIgnoreCase) ||
                    c.Apellidos.Contains(buscar, StringComparison.OrdinalIgnoreCase) ||
                    c.Cedula.Contains(buscar, StringComparison.Ordinal));
            }
            return Task.FromResult<IReadOnlyList<Cliente>>(consulta.OrderBy(c => c.Apellidos).ThenBy(c => c.Nombres).ToList());
        }
    }

    public Task<Cliente> InsertarAsync(NuevoCliente c, CancellationToken ct = default)
    {
        lock (_bloqueo)
        {
            if (_clientes.Any(x => x.Cedula == c.Cedula))
                throw new RegistroDuplicadoException("cedula", "Ya existe un cliente con esa cédula.");
            if (_clientes.Any(x => x.Correo == c.Correo))
                throw new RegistroDuplicadoException("correo", "Ya existe un cliente con ese correo.");

            var nuevo = new Cliente(_siguienteId++, c.Nombres, c.Apellidos, c.Cedula, c.Correo, c.Telefono, c.Direccion, DateTimeOffset.UtcNow);
            _clientes.Add(nuevo);
            return Task.FromResult(nuevo);
        }
    }
}

/// <summary>Repositorio de usuarios en memoria con la misma lógica de bloqueo del SQL.</summary>
public sealed class UsuarioRepositoryEnMemoria(TimeProvider? reloj = null) : IUsuarioRepository
{
    private readonly Dictionary<string, Usuario> _usuarios = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _bloqueo = new();
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;
    private int _siguienteId = 1;

    public Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct = default)
    {
        lock (_bloqueo) return Task.FromResult(_usuarios.GetValueOrDefault(correo.Trim()));
    }

    public Task<ResultadoIntentoFallido> RegistrarFalloAsync(int usuarioId, int maximo, int minutosBloqueo, CancellationToken ct = default)
    {
        lock (_bloqueo)
        {
            var u = _usuarios.Values.Single(x => x.Id == usuarioId);
            var intentos = u.IntentosFallidos + 1;
            DateTimeOffset? bloqueado = null;
            if (intentos >= maximo)
            {
                bloqueado = _reloj.GetUtcNow().AddMinutes(minutosBloqueo);
                intentos = 0;
            }
            _usuarios[u.Correo] = u with { IntentosFallidos = intentos, BloqueadoHasta = bloqueado ?? u.BloqueadoHasta };
            return Task.FromResult(new ResultadoIntentoFallido(bloqueado is null ? intentos : maximo, bloqueado));
        }
    }

    public Task RegistrarExitoAsync(int usuarioId, CancellationToken ct = default)
    {
        lock (_bloqueo)
        {
            var u = _usuarios.Values.Single(x => x.Id == usuarioId);
            _usuarios[u.Correo] = u with { IntentosFallidos = 0, BloqueadoHasta = null };
        }
        return Task.CompletedTask;
    }

    public Task CrearSiNoExisteAsync(string nombre, string correo, string contrasenaHash, string rol, CancellationToken ct = default)
    {
        lock (_bloqueo)
        {
            if (!_usuarios.ContainsKey(correo))
                _usuarios[correo] = new Usuario(_siguienteId++, nombre, correo.ToLowerInvariant(), contrasenaHash, rol, true, 0, null);
        }
        return Task.CompletedTask;
    }

    public Usuario? LeerPorId(int id)
    {
        lock (_bloqueo) return _usuarios.Values.SingleOrDefault(u => u.Id == id);
    }

    /// <summary>Cambia el nombre (simula una edición en la base de datos).</summary>
    public void CambiarNombre(string correo, string nombre)
    {
        lock (_bloqueo) _usuarios[correo] = _usuarios[correo] with { Nombre = nombre };
    }

    public Usuario? Leer(string correo)
    {
        lock (_bloqueo) return _usuarios.GetValueOrDefault(correo);
    }
}

/// <summary>Reloj que se puede adelantar en las pruebas.</summary>
public sealed class RelojDePrueba(DateTimeOffset inicio) : TimeProvider
{
    private DateTimeOffset _ahora = inicio;
    public override DateTimeOffset GetUtcNow() => _ahora;
    public void Avanzar(TimeSpan tiempo) => _ahora += tiempo;
}
