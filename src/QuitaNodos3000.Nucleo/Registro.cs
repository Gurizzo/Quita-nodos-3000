using System.Text;

namespace QuitaNodos3000.Nucleo;

/// <summary>Registro en archivo, compartido por la app y el servicio. Rota al pasar de 2 MB.</summary>
public static class Registro
{
    private const long MaximoBytes = 2 * 1024 * 1024;
    private static readonly object Candado = new();

    /// <summary>Quién escribe: "app" o "servicio".</summary>
    public static string Origen { get; set; } = "app";

    /// <summary>Se dispara con cada línea escrita (lo usa el servicio para mandarla también a la consola).</summary>
    public static event Action<string>? LineaEscrita;

    public static void Info(string mensaje) => Escribir("INFO ", mensaje);
    public static void Aviso(string mensaje) => Escribir("AVISO", mensaje);
    public static void Error(string mensaje) => Escribir("ERROR", mensaje);

    private static void Escribir(string nivel, string mensaje)
    {
        var linea = $"{DateTime.Now:dd/MM/yyyy HH:mm:ss} [{nivel}] ({Origen}) {mensaje}";
        LineaEscrita?.Invoke(linea);
        lock (Candado)
        {
            for (var intento = 0; intento < 3; intento++)
            {
                try
                {
                    Directory.CreateDirectory(RutasApp.CarpetaRegistro);
                    var info = new FileInfo(RutasApp.ArchivoRegistro);
                    if (info.Exists && info.Length > MaximoBytes)
                        File.Move(RutasApp.ArchivoRegistro, Path.ChangeExtension(RutasApp.ArchivoRegistro, ".anterior.log"), overwrite: true);

                    using var fs = new FileStream(RutasApp.ArchivoRegistro, FileMode.Append, FileAccess.Write,
                        FileShare.ReadWrite | FileShare.Delete);
                    var bytes = Encoding.UTF8.GetBytes(linea + Environment.NewLine);
                    fs.Write(bytes, 0, bytes.Length);
                    return;
                }
                catch (IOException)
                {
                    Thread.Sleep(50); // la app y el servicio pueden escribir a la vez
                }
                catch
                {
                    return; // sin permiso de escritura: no se frena el trabajo por el registro
                }
            }
        }
    }

    /// <summary>Las últimas <paramref name="cantidad"/> líneas del registro.</summary>
    public static string[] Ultimas(int cantidad)
    {
        try
        {
            if (!File.Exists(RutasApp.ArchivoRegistro)) return [];
            using var fs = new FileStream(RutasApp.ArchivoRegistro, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            const int ventana = 128 * 1024;
            if (fs.Length > ventana) fs.Seek(-ventana, SeekOrigin.End);
            using var lector = new StreamReader(fs, Encoding.UTF8);
            var lineas = lector.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.TrimEnd('\r')).ToArray();
            return lineas.Length <= cantidad ? lineas : lineas[^cantidad..];
        }
        catch
        {
            return [];
        }
    }
}
