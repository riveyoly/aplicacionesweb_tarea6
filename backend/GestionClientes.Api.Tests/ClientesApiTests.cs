using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static GestionClientes.Api.Tests.Utilidades;

namespace GestionClientes.Api.Tests;

/// <summary>Pruebas de integración: seleccionar e insertar clientes.</summary>
public class ClientesApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private static object ClienteValido(string cedula, string correo) => new
    {
        nombres = "Ana Sofía",
        apellidos = "López Vaca",
        cedula,
        correo,
        telefono = "0998877665",
        direccion = "Av. Amazonas N23-45, Quito"
    };

    [Fact]
    public async Task Listar_SinSesion_Devuelve401()
    {
        var respuesta = await api.CrearNavegador().GetAsync("/api/clientes");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Crear_SinSesion_Devuelve401AntesQueCsrf()
    {
        var respuesta = await PostAsync(api.CrearNavegador(), "/api/clientes", ClienteValido("1103456784", "a@correo.com"), null);
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Crear_SinTokenCsrf_Devuelve403()
    {
        var navegador = api.CrearNavegador();
        await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);

        var respuesta = await PostAsync(navegador, "/api/clientes", ClienteValido("1103456784", "b@correo.com"), xsrf: null);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("Token CSRF inválido o ausente", cuerpo.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Crear_ConTokenCsrfAnteriorAlLogin_Devuelve403()
    {
        // El token emitido antes del login queda ligado al usuario anónimo
        var navegador = api.CrearNavegador();
        var xsrfAnonimo = await ObtenerXsrfAsync(navegador);
        await PostAsync(navegador, "/api/auth/login",
            new { correo = ApiFactory.CorreoAdmin, contrasena = ApiFactory.ClaveAdmin }, xsrfAnonimo);

        var respuesta = await PostAsync(navegador, "/api/clientes", ClienteValido("0607890126", "c@correo.com"), xsrfAnonimo);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Crear_DatosInvalidos_Devuelve400ConErrores()
    {
        var navegador = api.CrearNavegador();
        var (_, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);

        var respuesta = await PostAsync(navegador, "/api/clientes", new
        {
            nombres = "A1", apellidos = "", cedula = "1234567890", correo = "x", telefono = "12", direccion = ""
        }, xsrf);
        var errores = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.True(errores.TryGetProperty("cedula", out _));
        Assert.True(errores.TryGetProperty("telefono", out _));
    }

    [Fact]
    public async Task Crear_Valido_Devuelve201_ApareceEnLaListaYDuplicadoDevuelve409()
    {
        var navegador = api.CrearNavegador();
        var (_, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoAdmin, ApiFactory.ClaveAdmin);

        var creado = await PostAsync(navegador, "/api/clientes", ClienteValido("1709876542", "ana.lopez@correo.com"), xsrf);
        var cliente = await creado.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);
        Assert.True(cliente.GetProperty("id").GetInt32() > 0);
        Assert.NotNull(creado.Headers.Location);

        var lista = await navegador.GetFromJsonAsync<JsonElement>("/api/clientes?buscar=lópez");
        Assert.Contains(lista.EnumerateArray(), c => c.GetProperty("cedula").GetString() == "1709876542");

        var duplicado = await PostAsync(navegador, "/api/clientes", ClienteValido("1709876542", "otro@correo.com"), xsrf);
        var problema = await duplicado.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Conflict, duplicado.StatusCode);
        Assert.Equal("application/problem+json", duplicado.Content.Headers.ContentType?.MediaType);
        Assert.True(problema.GetProperty("errors").TryGetProperty("cedula", out _));
    }

    [Fact]
    public async Task Crear_ConRolConsulta_Devuelve403PeroPuedeListar()
    {
        var navegador = api.CrearNavegador();
        var (_, xsrf) = await LoginAsync(navegador, ApiFactory.CorreoConsulta, ApiFactory.ClaveConsulta);

        var lista = await navegador.GetAsync("/api/clientes");
        var crear = await PostAsync(navegador, "/api/clientes", ClienteValido("1305678904", "d@correo.com"), xsrf);

        Assert.Equal(HttpStatusCode.OK, lista.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, crear.StatusCode);
    }
}
