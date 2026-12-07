using GestionClientes.Api.Models;
using Npgsql;
using NpgsqlTypes;

namespace GestionClientes.Api.Repositories;

/// <summary>
/// Acceso a la tabla clientes SOLO mediante los procedimientos almacenados
/// definidos en database/02_procedimientos.sql.
/// </summary>
public sealed class ClienteRepository(NpgsqlDataSource dataSource) : IClienteRepository
{
    public async Task<IReadOnlyList<Cliente>> ListarAsync(string? buscar, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand(
            "SELECT id, nombres, apellidos, cedula, correo, telefono, direccion, fecha_registro " +
            "FROM fn_listar_clientes($1)");
        cmd.Parameters.Add(new NpgsqlParameter
        {
            NpgsqlDbType = NpgsqlDbType.Varchar,
            Value = string.IsNullOrWhiteSpace(buscar) ? DBNull.Value : buscar.Trim()
        });

        var clientes = new List<Cliente>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            clientes.Add(new Cliente(
                Id: reader.GetInt32(0),
                Nombres: reader.GetString(1),
                Apellidos: reader.GetString(2),
                Cedula: reader.GetString(3).Trim(),
                Correo: reader.GetString(4),
                Telefono: reader.GetString(5),
                Direccion: reader.GetString(6),
                FechaRegistro: reader.GetFieldValue<DateTimeOffset>(7)));
        }
        return clientes;
    }

    public async Task<Cliente> InsertarAsync(NuevoCliente c, CancellationToken ct = default)
    {
        // Los dos ultimos argumentos son los parametros de salida p_id y p_fecha_registro
        await using var cmd = dataSource.CreateCommand(
            "CALL sp_insertar_cliente($1, $2, $3, $4, $5, $6, NULL, NULL)");
        foreach (var valor in new[] { c.Nombres, c.Apellidos, c.Cedula, c.Correo, c.Telefono, c.Direccion })
        {
            cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Varchar, Value = valor });
        }

        try
        {
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            await reader.ReadAsync(ct);
            var id = reader.GetInt32(0);
            var fecha = reader.GetFieldValue<DateTimeOffset>(1);
            return new Cliente(id, c.Nombres, c.Apellidos, c.Cedula, c.Correo, c.Telefono, c.Direccion, fecha);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw ex.ConstraintName switch
            {
                "uq_clientes_cedula" => new RegistroDuplicadoException("cedula", "Ya existe un cliente con esa cédula."),
                "uq_clientes_correo" => new RegistroDuplicadoException("correo", "Ya existe un cliente con ese correo."),
                _ => new RegistroDuplicadoException("", "El cliente ya existe.")
            };
        }
    }
}
