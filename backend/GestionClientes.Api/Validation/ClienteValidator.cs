using System.Net.Mail;
using System.Text.RegularExpressions;
using GestionClientes.Api.Models;

namespace GestionClientes.Api.Validation;

/// <summary>
/// Reglas de validación del cliente (las mismas que aplica el formulario de Angular).
/// Devuelve los errores agrupados por campo para responder 400 ValidationProblem.
/// </summary>
public static partial class ClienteValidator
{
    [GeneratedRegex(@"^[\p{L} ]+$")]
    private static partial Regex SoloLetras();

    [GeneratedRegex(@"^[0-9]{7,10}$")]
    private static partial Regex Telefono();

    public static (NuevoCliente? Cliente, Dictionary<string, string[]> Errores) Validar(NuevoClienteRequest? r)
    {
        var errores = new Dictionary<string, string[]>();
        if (r is null)
        {
            errores[""] = ["La solicitud no tiene datos."];
            return (null, errores);
        }

        var nombres = Limpiar(r.Nombres);
        var apellidos = Limpiar(r.Apellidos);
        var cedula = (r.Cedula ?? "").Trim();
        var correo = (r.Correo ?? "").Trim().ToLowerInvariant();
        var telefono = (r.Telefono ?? "").Trim();
        var direccion = Limpiar(r.Direccion);

        ValidarNombre("nombres", "Los nombres", nombres, errores);
        ValidarNombre("apellidos", "Los apellidos", apellidos, errores);

        if (cedula.Length == 0) errores["cedula"] = ["La cédula es obligatoria."];
        else if (!CedulaEcuatoriana.EsValida(cedula)) errores["cedula"] = ["La cédula no es válida."];

        if (correo.Length == 0) errores["correo"] = ["El correo es obligatorio."];
        else if (correo.Length > 120) errores["correo"] = ["El correo admite máximo 120 caracteres."];
        else if (!EsCorreo(correo)) errores["correo"] = ["El correo no tiene un formato válido."];

        if (telefono.Length == 0) errores["telefono"] = ["El teléfono es obligatorio."];
        else if (!Telefono().IsMatch(telefono)) errores["telefono"] = ["El teléfono debe tener de 7 a 10 dígitos."];

        if (direccion.Length == 0) errores["direccion"] = ["La dirección es obligatoria."];
        else if (direccion.Length is < 5 or > 200) errores["direccion"] = ["La dirección debe tener de 5 a 200 caracteres."];

        return errores.Count > 0
            ? (null, errores)
            : (new NuevoCliente(nombres, apellidos, cedula, correo, telefono, direccion), errores);
    }

    private static void ValidarNombre(string campo, string etiqueta, string valor, Dictionary<string, string[]> errores)
    {
        if (valor.Length == 0) errores[campo] = [$"{etiqueta} son obligatorios."];
        else if (valor.Length is < 2 or > 80) errores[campo] = [$"{etiqueta} deben tener de 2 a 80 caracteres."];
        else if (!SoloLetras().IsMatch(valor)) errores[campo] = [$"{etiqueta} solo admiten letras y espacios."];
    }

    /// <summary>Quita espacios al inicio y al final y deja un solo espacio entre palabras.</summary>
    private static string Limpiar(string? valor) =>
        string.Join(' ', (valor ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static bool EsCorreo(string correo) =>
        MailAddress.TryCreate(correo, out var direccion)
        && direccion.Address == correo
        && correo[(correo.IndexOf('@') + 1)..].Contains('.');
}
