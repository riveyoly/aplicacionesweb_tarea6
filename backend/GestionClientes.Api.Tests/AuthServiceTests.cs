using GestionClientes.Api.Configuration;
using GestionClientes.Api.Models;
using GestionClientes.Api.Services;
using GestionClientes.Api.Tests.Fakes;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GestionClientes.Api.Tests;

public class AuthServiceTests
{
    private const string Correo = "yolanda.rivera@gestion.local";

    // Contraseña generada en cada ejecución: no hay credenciales fijas en las pruebas.
    private readonly string _clave = $"Prueba-{Guid.NewGuid():N}";
    private readonly RelojDePrueba _reloj = new(new DateTimeOffset(2026, 11, 29, 12, 0, 0, TimeSpan.Zero));
    private readonly UsuarioRepositoryEnMemoria _usuarios;
    private readonly AuthService _servicio;

    public AuthServiceTests()
    {
        var hasher = new PasswordHasher<Usuario>();
        _usuarios = new UsuarioRepositoryEnMemoria(_reloj);
        _usuarios.CrearSiNoExisteAsync("Yolanda Rivera", Correo, hasher.HashPassword(null!, _clave), Roles.Administrador).Wait();

        var opciones = Options.Create(new SeguridadOptions { MaxIntentosLogin = 3, MinutosBloqueo = 5 });
        _servicio = new AuthService(_usuarios, hasher, opciones, _reloj, NullLogger<AuthService>.Instance);
    }

    [Fact]
    public async Task CredencialesCorrectas_DevuelveUsuario()
    {
        var r = await _servicio.IniciarSesionAsync(Correo.ToUpperInvariant(), _clave);

        Assert.Equal(EstadoLogin.Exitoso, r.Estado);
        Assert.Equal("Yolanda Rivera", r.Usuario!.Nombre);
        Assert.Equal(Roles.Administrador, r.Usuario.Rol);
    }

    [Fact]
    public async Task CorreoInexistente_EsCredencialInvalidaSinRevelarIntentos()
    {
        var r = await _servicio.IniciarSesionAsync("nadie@gestion.local", _clave);

        Assert.Equal(EstadoLogin.CredencialesInvalidas, r.Estado);
        Assert.Null(r.IntentosRestantes);
    }

    [Fact]
    public async Task ContrasenaIncorrecta_DescuentaIntentos()
    {
        var r1 = await _servicio.IniciarSesionAsync(Correo, "mala");
        var r2 = await _servicio.IniciarSesionAsync(Correo, "mala");

        Assert.Equal(2, r1.IntentosRestantes);
        Assert.Equal(1, r2.IntentosRestantes);
    }

    [Fact]
    public async Task AlLlegarAlMaximo_BloqueaYNiLaClaveCorrectaEntra()
    {
        for (var i = 0; i < 2; i++) await _servicio.IniciarSesionAsync(Correo, "mala");
        var bloqueo = await _servicio.IniciarSesionAsync(Correo, "mala");
        var conClaveCorrecta = await _servicio.IniciarSesionAsync(Correo, _clave);

        Assert.Equal(EstadoLogin.Bloqueado, bloqueo.Estado);
        Assert.Equal(300, bloqueo.SegundosBloqueo);
        Assert.Equal(EstadoLogin.Bloqueado, conClaveCorrecta.Estado);
    }

    [Fact]
    public async Task PasadoElBloqueo_PuedeEntrarYReiniciaContador()
    {
        for (var i = 0; i < 3; i++) await _servicio.IniciarSesionAsync(Correo, "mala");
        _reloj.Avanzar(TimeSpan.FromMinutes(6));

        var r = await _servicio.IniciarSesionAsync(Correo, _clave);

        Assert.Equal(EstadoLogin.Exitoso, r.Estado);
        Assert.Equal(0, _usuarios.Leer(Correo)!.IntentosFallidos);
    }

    [Fact]
    public async Task LoginCorrecto_ReiniciaIntentosFallidos()
    {
        await _servicio.IniciarSesionAsync(Correo, "mala");
        await _servicio.IniciarSesionAsync(Correo, _clave);
        var r = await _servicio.IniciarSesionAsync(Correo, "mala");

        Assert.Equal(2, r.IntentosRestantes);
    }
}
