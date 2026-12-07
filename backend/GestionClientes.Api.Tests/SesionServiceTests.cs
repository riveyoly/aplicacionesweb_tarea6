using GestionClientes.Api.Configuration;
using GestionClientes.Api.Models;
using GestionClientes.Api.Services;
using GestionClientes.Api.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GestionClientes.Api.Tests;

public class SesionServiceTests
{
    private readonly RelojDePrueba _reloj = new(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
    private readonly SesionRepositoryEnMemoria _repositorio;
    private readonly SesionService _servicio;
    private readonly int _usuarioId;

    public SesionServiceTests()
    {
        var usuarios = new UsuarioRepositoryEnMemoria(_reloj);
        usuarios.CrearSiNoExisteAsync("Yolanda Rivera", "yolanda@gestion.local", "hash", Roles.Administrador).Wait();
        _usuarioId = usuarios.Leer("yolanda@gestion.local")!.Id;
        _repositorio = new SesionRepositoryEnMemoria(usuarios, _reloj);
        _servicio = new SesionService(_repositorio, Options.Create(new SeguridadOptions { MinutosSesion = 20 }),
            NullLogger<SesionService>.Instance);
    }

    [Fact]
    public async Task EnLaBaseSoloSeGuardaElHashDelSid()
    {
        var (sid, _) = await _servicio.CrearAsync(_usuarioId);
        var hash = SesionService.Hash(sid);

        Assert.Equal(64, sid.Length);
        Assert.Equal(64, hash.Length);
        Assert.NotEqual(sid.ToLowerInvariant(), hash);
        Assert.True(_repositorio.ContieneHash(hash));
        Assert.False(_repositorio.ContieneHash(sid));
    }

    [Fact]
    public async Task CadaSesionTieneUnSidDistinto()
    {
        var (a, _) = await _servicio.CrearAsync(_usuarioId);
        var (b, _) = await _servicio.CrearAsync(_usuarioId);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public async Task SesionVigente_DevuelveElUsuarioYExtiendeElVencimiento()
    {
        var (sid, expiraInicial) = await _servicio.CrearAsync(_usuarioId);
        _reloj.Avanzar(TimeSpan.FromMinutes(10));

        var sesion = await _servicio.ValidarAsync(sid);

        Assert.NotNull(sesion);
        Assert.Equal("Yolanda Rivera", sesion.Usuario.Nombre);
        Assert.True(sesion.ExpiraUtc > expiraInicial);
    }

    [Fact]
    public async Task TrasVeinteMinutosSinActividad_LaSesionVence()
    {
        var (sid, _) = await _servicio.CrearAsync(_usuarioId);
        _reloj.Avanzar(TimeSpan.FromMinutes(21));

        Assert.Null(await _servicio.ValidarAsync(sid));
    }

    [Fact]
    public async Task SesionCerrada_YaNoEsValida()
    {
        var (sid, _) = await _servicio.CrearAsync(_usuarioId);
        await _servicio.CerrarAsync(sid);

        Assert.Null(await _servicio.ValidarAsync(sid));
        Assert.True(_repositorio.EstaCerrada(SesionService.Hash(sid)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no-existe")]
    public async Task SidVacioOInexistente_NoEsValido(string? sid) =>
        Assert.Null(await _servicio.ValidarAsync(sid));
}

public class ValidacionPasivaTests
{
    [Fact]
    public async Task ValidacionPasiva_NoExtiendeElVencimiento_YLaSesionIgualExpira()
    {
        var reloj = new RelojDePrueba(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
        var usuarios = new UsuarioRepositoryEnMemoria(reloj);
        await usuarios.CrearSiNoExisteAsync("Yolanda Rivera", "y@gestion.local", "hash", Roles.Administrador);
        var servicio = new SesionService(new SesionRepositoryEnMemoria(usuarios, reloj),
            Options.Create(new SeguridadOptions { MinutosSesion = 20 }), NullLogger<SesionService>.Instance);
        var (sid, expiraInicial) = await servicio.CrearAsync(usuarios.Leer("y@gestion.local")!.Id);

        // Verificaciones automáticas cada pocos minutos: no cuentan como actividad
        for (var i = 0; i < 3; i++)
        {
            reloj.Avanzar(TimeSpan.FromMinutes(5));
            var sesion = await servicio.ValidarAsync(sid, extender: false);
            Assert.NotNull(sesion);
            Assert.Equal(expiraInicial, sesion.ExpiraUtc);
        }

        reloj.Avanzar(TimeSpan.FromMinutes(6)); // 21 minutos sin actividad real
        Assert.Null(await servicio.ValidarAsync(sid, extender: false));
    }
}
