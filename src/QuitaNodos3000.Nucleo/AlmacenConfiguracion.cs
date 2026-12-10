using System.Text.Encodings.Web;
using System.Text.Json;

namespace QuitaNodos3000.Nucleo;

/// <summary>Lee y guarda perfiles.json. La escritura es atómica para que el servicio nunca lea un archivo a medias.</summary>
public static class AlmacenConfiguracion
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static ConfiguracionApp Cargar() => Cargar(RutasApp.ArchivoPerfiles);

    public static ConfiguracionApp Cargar(string ruta)
    {
        for (var intento = 0; ; intento++)
        {
            try
            {
                if (!File.Exists(ruta)) return new ConfiguracionApp();
                using var fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                return JsonSerializer.Deserialize<ConfiguracionApp>(fs, Opciones) ?? new ConfiguracionApp();
            }
            catch (IOException) when (intento < 5)
            {
                Thread.Sleep(100); // la app puede estar guardando justo ahora
            }
        }
    }

    public static void Guardar(ConfiguracionApp configuracion) => Guardar(configuracion, RutasApp.ArchivoPerfiles);

    public static void Guardar(ConfiguracionApp configuracion, string ruta)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        var temporal = ruta + ".tmp";
        File.WriteAllText(temporal, JsonSerializer.Serialize(configuracion, Opciones));
        File.Move(temporal, ruta, overwrite: true);
    }

    public static string Serializar(ConfiguracionApp configuracion) => JsonSerializer.Serialize(configuracion, Opciones);
}
