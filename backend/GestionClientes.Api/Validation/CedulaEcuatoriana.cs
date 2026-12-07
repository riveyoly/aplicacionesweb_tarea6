namespace GestionClientes.Api.Validation;

/// <summary>
/// Valida una cédula ecuatoriana: 10 dígitos, provincia 01-24 (o 30),
/// tercer dígito menor a 6 y dígito verificador con el algoritmo módulo 10.
/// </summary>
public static class CedulaEcuatoriana
{
    private static readonly int[] Coeficientes = [2, 1, 2, 1, 2, 1, 2, 1, 2];

    public static bool EsValida(string? cedula)
    {
        if (cedula is null || cedula.Length != 10 || !cedula.All(char.IsAsciiDigit)) return false;

        var provincia = int.Parse(cedula[..2]);
        if (provincia is < 1 or > 24 && provincia != 30) return false;
        if (cedula[2] - '0' >= 6) return false;

        var suma = 0;
        for (var i = 0; i < 9; i++)
        {
            var producto = (cedula[i] - '0') * Coeficientes[i];
            suma += producto > 9 ? producto - 9 : producto;
        }

        var verificador = (10 - suma % 10) % 10;
        return verificador == cedula[9] - '0';
    }
}
