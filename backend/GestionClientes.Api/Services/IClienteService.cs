using GestionClientes.Api.Models;

namespace GestionClientes.Api.Services;

public interface IClienteService
{
    Task<IReadOnlyList<Cliente>> ListarAsync(string? buscar, CancellationToken ct = default);
    Task<ResultadoCrearCliente> CrearAsync(NuevoClienteRequest? solicitud, CancellationToken ct = default);
}

/// <summary>
/// Resultado de crear un cliente: el registro creado, los errores de validación
/// (400) o el conflicto por cédula/correo repetidos (409).
/// </summary>
public sealed record ResultadoCrearCliente(
    Cliente? Cliente,
    IDictionary<string, string[]>? Errores = null,
    string? CampoConflicto = null,
    string? MensajeConflicto = null)
{
    public static ResultadoCrearCliente Creado(Cliente cliente) => new(cliente);
    public static ResultadoCrearCliente Invalido(IDictionary<string, string[]> errores) => new(null, errores);
    public static ResultadoCrearCliente Conflicto(string campo, string mensaje) => new(null, null, campo, mensaje);
}
