namespace GestionClientes.Api.Models;

/// <summary>Registro de la tabla clientes (lo devuelve fn_listar_clientes).</summary>
public sealed record Cliente(
    int Id,
    string Nombres,
    string Apellidos,
    string Cedula,
    string Correo,
    string Telefono,
    string Direccion,
    DateTimeOffset FechaRegistro);

/// <summary>Datos que llegan desde el formulario de Angular para crear un cliente.</summary>
public sealed record NuevoClienteRequest(
    string? Nombres,
    string? Apellidos,
    string? Cedula,
    string? Correo,
    string? Telefono,
    string? Direccion);

/// <summary>Datos ya validados y normalizados que se envian a sp_insertar_cliente.</summary>
public sealed record NuevoCliente(
    string Nombres,
    string Apellidos,
    string Cedula,
    string Correo,
    string Telefono,
    string Direccion);
