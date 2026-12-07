using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static GestionClientes.Api.Tests.Utilidades;

namespace GestionClientes.Api.Tests;

/// <summary>Pruebas de integración del inicio y cierre de sesión.</summary>
public class AuthApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Csrf_EntregaCookieLegibleParaAngular()
    {
        var respuesta = await api.CrearNavegador().GetAsync("/api/auth/csrf");
        var cookie = EncabezadoCookie(respuesta, "XSRF-TOKEN")!.ToLowerInvariant();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.DoesNotContain("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Fact]
    public async Task Login_SinTokenCsrf_Devuelve403()
    {
        var navegador = api.CrearNavegador();
        await ObtenerXsrfAsync(navegador);

        var respuesta = await PostAsync(navegador, "/api/auth/login",
            new { correo = ApiFactory.CorreoAdmin, contrasena = ApiFactory.ClaveAdmin }, xsrf: null);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Login_DatosInvalidos_Devuelve400ConErroresPorCampo()
    {
        var navegador = api.CrearNavegador();
        var xsrf = await ObtenerXsrfAsync(navegador);

        var respuesta = await PostAsync(navegador, "/api/auth/login", new { correo = "no-es-correo", contrasena = "" }, xsrf);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.True(cuerpo.GetProperty("errors").EnumerateObject().Count() >= 2);
    }

    [Fact]
    public async Task Login_ContrasenaIncorrecta_Devuelve401ConIntentosRestantes()
    {
        var (respuesta, _) = await LoginAsync(api.CrearNavegador(), ApiFactory.CorreoConsulta, "incorrecta");
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("Correo o contraseña incorrectos", cuerpo.GetProperty("title").GetString());
        Assert.True(cuerpo.GetProperty("intentosRestantes").GetInt32() < 5);

        // Un login correcto reinicia el contador
        var (correcto, _) = await LoginAsync(api.CrearNavegador(), ApiFactory.CorreoConsulta, ApiFactory.ClaveConsulta);
        Assert.Equal(HttpStatusCode.OK, correcto.StatusCode);
    }

    [Fact]
    public async Task Login_Correcto_CreaCookieSeguraYDevuelve200()
    {
        var (respuesta, _) = await LoginAsync(api.CrearNavegador(), ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);
        var cookie = EncabezadoCookie(respuesta, "YolandaSesion")!.ToLowerInvariant();
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Equal("Administrador", cuerpo.GetProperty("usuario").GetProperty("rol").GetString());
        Assert.True(cuerpo.GetProperty("expiraUtc").GetDateTimeOffset() > DateTimeOffset.UtcNow);
        // La contraseña o su hash nunca se devuelven
        Assert.DoesNotContain("contrasena", cuerpo.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_RegeneraLaSesion_LaCookieAnteriorDejaDeServir()
    {
        var navegador = api.CrearNavegador();
        var (primero, _) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);
        var (segundo, _) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);
        var sesionAnterior = Cookie(primero, "YolandaSesion");
        var sesionNueva = Cookie(segundo, "YolandaSesion");

        Assert.NotEqual(sesionAnterior, sesionNueva);
        Assert.Equal(HttpStatusCode.Unauthorized, await MeConCookieAsync(sesionAnterior!));
        Assert.Equal(HttpStatusCode.OK, await MeConCookieAsync(sesionNueva!));
    }

    [Fact]
    public async Task Me_SinSesion_Devuelve401()
    {
        var respuesta = await api.CrearNavegador().GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Logout_EliminaLaSesionDelServidor()
    {
        var navegador = api.CrearNavegador();
        var (login, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);
        var sesion = Cookie(login, "YolandaSesion")!;

        var logout = await PostAsync(navegador, "/api/auth/logout", null, xsrf);

        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await navegador.GetAsync("/api/auth/me")).StatusCode);
        // Aunque alguien guardó una copia de la cookie, ya no sirve
        Assert.Equal(HttpStatusCode.Unauthorized, await MeConCookieAsync(sesion));
    }

    [Fact]
    public async Task RespuestasDeLaApi_NoSeGuardanEnCache()
    {
        var respuesta = await api.CrearNavegador().GetAsync("/api/auth/csrf");
        Assert.True(respuesta.Headers.CacheControl?.NoStore);
    }

    private async Task<HttpStatusCode> MeConCookieAsync(string valorCookie)
    {
        var solicitud = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        solicitud.Headers.Add("Cookie", $"YolandaSesion={valorCookie}");
        return (await api.CrearSinCookies().SendAsync(solicitud)).StatusCode;
    }
}

/// <summary>Bloqueo por intentos fallidos. Fábrica propia para no afectar a las demás pruebas.</summary>
public class BloqueoApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task QuintoIntentoFallido_Devuelve429ConRetryAfter()
    {
        HttpResponseMessage? ultima = null;
        for (var i = 0; i < 5; i++)
        {
            (ultima, _) = await LoginAsync(api.CrearNavegador(), ApiFactory.CorreoAdmin, "incorrecta");
        }
        var cuerpo = await ultima!.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.TooManyRequests, ultima.StatusCode);
        Assert.NotNull(ultima.Headers.RetryAfter);
        Assert.True(cuerpo.GetProperty("segundosEspera").GetInt32() > 0);

        // Mientras dure el bloqueo, ni la contraseña correcta entra
        var (correcta, _) = await LoginAsync(api.CrearNavegador(), ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);
        Assert.Equal(HttpStatusCode.TooManyRequests, correcta.StatusCode);
    }
}
