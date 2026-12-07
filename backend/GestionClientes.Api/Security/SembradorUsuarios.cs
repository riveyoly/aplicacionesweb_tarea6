using GestionClientes.Api.Models;
using GestionClientes.Api.Repositories;
using Microsoft.AspNetCore.Identity;

namespace GestionClientes.Api.Security;

/// <summary>
/// Crea los usuarios de ejemplo al arrancar (si no existen). Las contraseñas
/// se leen de las variables SEED_ADMIN_PASSWORD y SEED_CONSULTA_PASSWORD del
/// archivo .env y se guardan con hash PBKDF2: no hay contraseñas en el código.
/// También sirve para esperar a que PostgreSQL esté listo.
/// </summary>
public static class SembradorUsuarios
{
    public static async Task SembrarUsuariosAsync(this WebApplication app, int intentos = 15)
    {
        var config = app.Configuration;
        var semillas = new[]
        {
            (Nombre: config["SEED_ADMIN_NOMBRE"] ?? config["Semilla:AdminNombre"] ?? "Yolanda Rivera",
             Correo: config["SEED_ADMIN_CORREO"] ?? config["Semilla:AdminCorreo"] ?? "",
             Clave: config["SEED_ADMIN_PASSWORD"],
             Rol: Roles.Administrador),
            (Nombre: config["SEED_CONSULTA_NOMBRE"] ?? config["Semilla:ConsultaNombre"] ?? "Usuario Consulta",
             Correo: config["SEED_CONSULTA_CORREO"] ?? config["Semilla:ConsultaCorreo"] ?? "",
             Clave: config["SEED_CONSULTA_PASSWORD"],
             Rol: Roles.Consulta)
        };

        for (var intento = 1; intento <= intentos; intento++)
        {
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                var repositorio = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
                var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Usuario>>();

                foreach (var s in semillas)
                {
                    if (string.IsNullOrWhiteSpace(s.Clave) || string.IsNullOrWhiteSpace(s.Correo))
                    {
                        app.Logger.LogWarning("No se creó el usuario {Rol}: falta su contraseña o correo en .env.", s.Rol);
                        continue;
                    }
                    await repositorio.CrearSiNoExisteAsync(s.Nombre, s.Correo, hasher.HashPassword(null!, s.Clave), s.Rol);
                }

                app.Logger.LogInformation("Conexión con PostgreSQL establecida; usuarios de ejemplo verificados.");
                return;
            }
            catch (Exception ex) when (ex is Npgsql.NpgsqlException or System.Net.Sockets.SocketException or TimeoutException)
            {
                app.Logger.LogWarning("PostgreSQL aún no responde ({Mensaje}). Reintento {Intento}/{Total} en 3 s...",
                    ex.Message, intento, intentos);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        app.Logger.LogError("No se pudo conectar con PostgreSQL. Revise el archivo .env y que la base exista.");
    }
}
