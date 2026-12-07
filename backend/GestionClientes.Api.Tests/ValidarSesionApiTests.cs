using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static GestionClientes.Api.Tests.Utilidades;

namespace GestionClientes.Api.Tests;

/// <summary>
/// POST /api/auth/validar-sesion: Angular envía el nombre guardado en localStorage
/// y el backend confirma la sesión contra la tabla sesiones.
/// </summary>
public class ValidarSesionApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/auth/validar-sesion";
    private const string NombreAdmin = "Yolanda Rivera";

    [Fact]
    public async Task SinSesion_Devuelve401()
    {
        var navegador = api.CrearNavegador();
        var xsrf = await ObtenerXsrfAsync(navegador);

        var respuesta = await PostAsync(navegador, Url, new { nombreUsuario = NombreAdmin }, xsrf);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task NombreGuardadoCorrecto_Devuelve200ConUsuarioYVencimiento()
    {
        var navegador = api.CrearNavegador();
        var (_, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);

        var respuesta = await PostAsync(navegador, Url, new { nombreUsuario = NombreAdmin }, xsrf);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.True(cuerpo.GetProperty("valida").GetBoolean());
        Assert.Equal(NombreAdmin, cuerpo.GetProperty("usuario").GetProperty("nombre").GetString());
        Assert.True(cuerpo.GetProperty("expiraUtc").GetDateTimeOffset() > DateTimeOffset.UtcNow);
        Assert.True(cuerpo.TryGetProperty("validadaUtc", out _));
    }

    [Fact]
    public async Task SinNombreGuardado_Devuelve200ConElNombreDelServidor()
    {
        // Si el usuario borró el localStorage, Angular lo recupera del backend
        var navegador = api.CrearNavegador();
        var (_, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);

        var respuesta = await PostAsync(navegador, Url, new { nombreUsuario = (string?)null }, xsrf);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(NombreAdmin, cuerpo.GetProperty("usuario").GetProperty("nombre").GetString());
    }

    [Fact]
    public async Task NombreAlterado_Devuelve403YCierraLaSesion()
    {
        var navegador = api.CrearNavegador();
        var (_, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);

        var respuesta = await PostAsync(navegador, Url, new { nombreUsuario = "Otra Persona" }, xsrf);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("La sesión no corresponde al usuario guardado", cuerpo.GetProperty("title").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await navegador.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task SinTokenCsrf_Devuelve403()
    {
        var navegador = api.CrearNavegador();
        await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);

        var respuesta = await PostAsync(navegador, Url, new { nombreUsuario = NombreAdmin }, xsrf: null);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("Token CSRF inválido o ausente", cuerpo.GetProperty("title").GetString());
    }

    [Fact]
    public async Task NombreDemasiadoLargo_Devuelve400()
    {
        var navegador = api.CrearNavegador();
        var (_, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);

        var respuesta = await PostAsync(navegador, Url, new { nombreUsuario = new string('x', 101) }, xsrf);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task DespuesDelLogout_Devuelve401()
    {
        var navegador = api.CrearNavegador();
        var (_, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);
        var logout = await PostAsync(navegador, "/api/auth/logout", null, xsrf);
        var xsrfAnonimo = Cookie(logout, "XSRF-TOKEN");

        var respuesta = await PostAsync(navegador, Url, new { nombreUsuario = NombreAdmin }, xsrfAnonimo);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task CadaLoginGuardaUnaSesionNuevaEnLaBase()
    {
        var antes = api.Sesiones.Total;
        await LoginAsync(api.CrearNavegador(), ApiFactory.CorreoConsulta, ApiFactory.ClaveConsulta);
        await LoginAsync(api.CrearNavegador(), ApiFactory.CorreoConsulta, ApiFactory.ClaveConsulta);

        Assert.Equal(antes + 2, api.Sesiones.Total);
    }
}

public class ValidacionPasivaApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task ConEncabezadoPasivo_ValidaSinExtenderLaSesion()
    {
        var navegador = api.CrearNavegador();
        var (login, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);
        var expiraLogin = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("expiraUtc").GetDateTimeOffset();
        await Task.Delay(50);

        var solicitud = new HttpRequestMessage(HttpMethod.Post, "/api/auth/validar-sesion")
        {
            Content = JsonContent.Create(new { nombreUsuario = "Yolanda Rivera" })
        };
        solicitud.Headers.Add("X-XSRF-TOKEN", xsrf);
        solicitud.Headers.Add("X-Validacion-Pasiva", "1");
        var respuesta = await navegador.SendAsync(solicitud);
        var expiraPasiva = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("expiraUtc").GetDateTimeOffset();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(expiraLogin, expiraPasiva);
    }
}
