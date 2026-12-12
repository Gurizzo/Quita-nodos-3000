namespace QuitaNodos3000.Nucleo;

/// <summary>
/// Rutas y nombres compartidos entre la app y el servicio. La configuración vive en
/// %ProgramData%\QuitaNodos3000 para que los dos procesos lean el mismo archivo.
/// </summary>
public static class RutasApp
{
    public const string NombreServicio = "QuitaNodos3000";
    public const string NombreVisibleServicio = "Quita nodos 3000";
    public const string DescripcionServicio =
        "Quita nodos de los XML que llegan a las carpetas configuradas en Quita nodos 3000.";
    public const string ExeServicio = "QuitaNodos3000.Servicio.exe";
    public const string ExeApp = "QuitaNodos3000.exe";
    /// <summary>Subcarpeta, junto a la app, donde se publica el servicio.</summary>
    public const string SubcarpetaServicio = "servicio";

    public static string CarpetaDatos { get; private set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "QuitaNodos3000");

    /// <summary>Datos propios de cada usuario de Windows, que el servicio no necesita (aviso de versión nueva).</summary>
    public static string CarpetaUsuario { get; private set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuitaNodos3000");

    /// <summary>Cambia la carpeta de datos (pruebas, o la variable QUITANODOS_DATOS).</summary>
    public static void UsarCarpetaDatos(string carpeta) => CarpetaDatos = CarpetaUsuario = carpeta;

    public static string ArchivoPerfiles => Path.Combine(CarpetaDatos, "perfiles.json");
    public static string CarpetaRegistro => Path.Combine(CarpetaDatos, "registro");
    public static string ArchivoActualizaciones => Path.Combine(CarpetaUsuario, "actualizaciones.json");
    public static string ArchivoRegistro => Path.Combine(CarpetaRegistro, "actividad.log");

    /// <summary>Aplica QUITANODOS_DATOS si está definida (sirve para probar sin tocar ProgramData).</summary>
    public static void AplicarVariableDeEntorno()
    {
        var carpeta = Environment.GetEnvironmentVariable("QUITANODOS_DATOS");
        if (!string.IsNullOrWhiteSpace(carpeta)) UsarCarpetaDatos(carpeta);
    }
}
