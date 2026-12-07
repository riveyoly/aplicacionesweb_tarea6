using GestionClientes.Api.Models;
using GestionClientes.Api.Validation;

namespace GestionClientes.Api.Tests;

public class CedulaEcuatorianaTests
{
    [Theory]
    [InlineData("1712345675")]
    [InlineData("0912345675")]
    [InlineData("0104567896")]
    [InlineData("1709876542")]
    public void CedulaValida_DevuelveTrue(string cedula) => Assert.True(CedulaEcuatoriana.EsValida(cedula));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("171234567")]     // 9 dígitos
    [InlineData("17123456751")]   // 11 dígitos
    [InlineData("1712345670")]    // dígito verificador incorrecto
    [InlineData("2512345678")]    // provincia inexistente
    [InlineData("1772345675")]    // tercer dígito >= 6
    [InlineData("17123A5675")]    // letras
    public void CedulaInvalida_DevuelveFalse(string? cedula) => Assert.False(CedulaEcuatoriana.EsValida(cedula));
}

public class ClienteValidatorTests
{
    private static NuevoClienteRequest Valido() => new(
        "  Yolanda  ", "Rivera", "1712345675", " Yolanda.Rivera@Correo.com ", "0991234567", "Av. 10 de Agosto, Quito");

    [Fact]
    public void DatosValidos_NormalizaYNoDevuelveErrores()
    {
        var (cliente, errores) = ClienteValidator.Validar(Valido());

        Assert.Empty(errores);
        Assert.NotNull(cliente);
        Assert.Equal("Yolanda", cliente.Nombres);
        Assert.Equal("yolanda.rivera@correo.com", cliente.Correo);
    }

    [Fact]
    public void SolicitudNula_DevuelveError()
    {
        var (cliente, errores) = ClienteValidator.Validar(null);
        Assert.Null(cliente);
        Assert.NotEmpty(errores);
    }

    [Fact]
    public void DatosInvalidos_DevuelveUnErrorPorCampo()
    {
        var (cliente, errores) = ClienteValidator.Validar(
            new NuevoClienteRequest("A1", "", "1234567890", "correo", "12", "abc"));

        Assert.Null(cliente);
        Assert.Equal(
            ["apellidos", "cedula", "correo", "direccion", "nombres", "telefono"],
            errores.Keys.Order().ToArray());
    }

    [Theory]
    [InlineData("sin-arroba.com")]
    [InlineData("usuario@dominio")]
    [InlineData("a b@correo.com")]
    public void CorreoInvalido_EsRechazado(string correo)
    {
        var (_, errores) = ClienteValidator.Validar(Valido() with { Correo = correo });
        Assert.True(errores.ContainsKey("correo"));
    }
}
