using GestionClientes.Api.Models;
using GestionClientes.Api.Repositories;
using GestionClientes.Api.Validation;

namespace GestionClientes.Api.Services;

public sealed class ClienteService(IClienteRepository repositorio, ILogger<ClienteService> logger) : IClienteService
{
    private const int LargoMaximoBusqueda = 80;

    public Task<IReadOnlyList<Cliente>> ListarAsync(string? buscar, CancellationToken ct = default)
    {
        var filtro = buscar?.Trim();
        if (filtro?.Length > LargoMaximoBusqueda) filtro = filtro[..LargoMaximoBusqueda];
        return repositorio.ListarAsync(filtro, ct);
    }

    public async Task<ResultadoCrearCliente> CrearAsync(NuevoClienteRequest? solicitud, CancellationToken ct = default)
    {
        var (cliente, errores) = ClienteValidator.Validar(solicitud);
        if (cliente is null) return ResultadoCrearCliente.Invalido(errores);

        try
        {
            var creado = await repositorio.InsertarAsync(cliente, ct);
            logger.LogInformation("Cliente {Id} creado.", creado.Id);
            return ResultadoCrearCliente.Creado(creado);
        }
        catch (RegistroDuplicadoException ex)
        {
            return ResultadoCrearCliente.Conflicto(ex.Campo, ex.Message);
        }
    }
}
