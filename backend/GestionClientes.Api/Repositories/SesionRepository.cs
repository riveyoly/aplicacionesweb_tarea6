using GestionClientes.Api.Models;
using Npgsql;
using NpgsqlTypes;

namespace GestionClientes.Api.Repositories;

/// <summary>Acceso a la tabla sesiones mediante procedimientos almacenados.</summary>
public sealed class SesionRepository(NpgsqlDataSource dataSource) : ISesionRepository
{
    public async Task<DateTimeOffset> CrearAsync(string sidHash, int usuarioId, int minutos, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand("CALL sp_crear_sesion($1, $2, $3, NULL)");
        cmd.Parameters.Add(Texto(sidHash));
        cmd.Parameters.Add(Entero(usuarioId));
        cmd.Parameters.Add(Entero(minutos));

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        return reader.GetFieldValue<DateTimeOffset>(0);
    }

    public async Task<SesionValidada?> ValidarAsync(string sidHash, int minutos, bool extender, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand(
            "SELECT usuario_id, nombre, correo, rol, expira FROM fn_validar_sesion($1, $2, $3)");
        cmd.Parameters.Add(Texto(sidHash));
        cmd.Parameters.Add(Entero(minutos));
        cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Boolean, Value = extender });

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;

        var usuario = new UsuarioSesion(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3));
        return new SesionValidada(usuario, reader.GetFieldValue<DateTimeOffset>(4));
    }

    public async Task CerrarAsync(string sidHash, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand("CALL sp_cerrar_sesion($1)");
        cmd.Parameters.Add(Texto(sidHash));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static NpgsqlParameter Texto(string valor) => new() { NpgsqlDbType = NpgsqlDbType.Varchar, Value = valor };
    private static NpgsqlParameter Entero(int valor) => new() { NpgsqlDbType = NpgsqlDbType.Integer, Value = valor };
}
