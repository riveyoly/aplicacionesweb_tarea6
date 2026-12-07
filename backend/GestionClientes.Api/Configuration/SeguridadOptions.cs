namespace GestionClientes.Api.Configuration;

/// <summary>
/// Parametros de la sesion y del bloqueo por intentos fallidos.
/// Se leen de la seccion "Seguridad" de appsettings.json y se pueden
/// sobrescribir con variables de entorno (.env): SESSION_MINUTES,
/// LOGIN_MAX_INTENTOS y LOGIN_MINUTOS_BLOQUEO.
/// </summary>
public sealed class SeguridadOptions
{
    public const string Seccion = "Seguridad";

    public int MinutosSesion { get; set; } = 20;
    public int MaxIntentosLogin { get; set; } = 5;
    public int MinutosBloqueo { get; set; } = 5;

    public void AplicarVariablesEntorno(IConfiguration config)
    {
        if (int.TryParse(config["SESSION_MINUTES"], out var minutos) && minutos > 0) MinutosSesion = minutos;
        if (int.TryParse(config["LOGIN_MAX_INTENTOS"], out var maximo) && maximo > 0) MaxIntentosLogin = maximo;
        if (int.TryParse(config["LOGIN_MINUTOS_BLOQUEO"], out var bloqueo) && bloqueo > 0) MinutosBloqueo = bloqueo;
    }
}
