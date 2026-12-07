using GestionClientes.Api.Models;
using Npgsql;
using NpgsqlTypes;

namespace GestionClientes.Api.Repositories;

/// <summary>Acceso a la tabla usuarios mediante procedimientos almacenados.</summary>
public sealed class UsuarioRepository(NpgsqlDataSource dataSource) : IUsuarioRepository
{
    public async Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand(
            "SELECT id, nombre, correo, contrasena_hash, rol, activo, intentos_fallidos, bloqueado_hasta " +
            "FROM fn_usuario_por_correo($1)");
        cmd.Parameters.Add(Texto(correo));

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct)) return null;

        return new Usuario(
            Id: reader.GetInt32(0),
            Nombre: reader.GetString(1),
            Correo: reader.GetString(2),
            ContrasenaHash: reader.GetString(3),
            Rol: reader.GetString(4),
            Activo: reader.GetBoolean(5),
            IntentosFallidos: reader.GetInt32(6),
            BloqueadoHasta: reader.IsDBNull(7) ? null : reader.GetFieldValue<DateTimeOffset>(7));
    }

    public async Task<ResultadoIntentoFallido> RegistrarFalloAsync(int usuarioId, int maximo, int minutosBloqueo, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand("CALL sp_registrar_login_fallido($1, $2, $3, NULL, NULL)");
        cmd.Parameters.Add(Entero(usuarioId));
        cmd.Parameters.Add(Entero(maximo));
        cmd.Parameters.Add(Entero(minutosBloqueo));

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        var intentos = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
        DateTimeOffset? bloqueado = reader.IsDBNull(1) ? null : reader.GetFieldValue<DateTimeOffset>(1);
        return new ResultadoIntentoFallido(intentos, bloqueado);
    }

    public async Task RegistrarExitoAsync(int usuarioId, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand("CALL sp_registrar_login_exitoso($1)");
        cmd.Parameters.Add(Entero(usuarioId));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task CrearSiNoExisteAsync(string nombre, string correo, string contrasenaHash, string rol, CancellationToken ct = default)
    {
        await using var cmd = dataSource.CreateCommand("CALL sp_crear_usuario_si_no_existe($1, $2, $3, $4)");
        cmd.Parameters.Add(Texto(nombre));
        cmd.Parameters.Add(Texto(correo));
        cmd.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Text, Value = contrasenaHash });
        cmd.Parameters.Add(Texto(rol));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static NpgsqlParameter Texto(string valor) => new() { NpgsqlDbType = NpgsqlDbType.Varchar, Value = valor };
    private static NpgsqlParameter Entero(int valor) => new() { NpgsqlDbType = NpgsqlDbType.Integer, Value = valor };
}
