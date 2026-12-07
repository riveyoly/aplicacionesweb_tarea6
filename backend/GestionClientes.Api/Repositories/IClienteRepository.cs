using GestionClientes.Api.Models;

namespace GestionClientes.Api.Repositories;

public interface IClienteRepository
{
    /// <summary>Llama a fn_listar_clientes(p_buscar).</summary>
    Task<IReadOnlyList<Cliente>> ListarAsync(string? buscar, CancellationToken ct = default);

    /// <summary>Llama a sp_insertar_cliente y devuelve el registro creado.</summary>
    /// <exception cref="RegistroDuplicadoException">La cédula o el correo ya existen.</exception>
    Task<Cliente> InsertarAsync(NuevoCliente cliente, CancellationToken ct = default);
}

/// <summary>Se lanza cuando PostgreSQL rechaza un valor repetido (error 23505).</summary>
public sealed class RegistroDuplicadoException(string campo, string mensaje) : Exception(mensaje)
{
    public string Campo { get; } = campo;
}
