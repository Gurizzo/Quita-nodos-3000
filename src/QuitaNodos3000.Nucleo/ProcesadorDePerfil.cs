namespace QuitaNodos3000.Nucleo;

public sealed record ResultadoProceso(int Procesados, int Omitidos, int Errores, int NodosQuitados);

/// <summary>Procesa los XML de la carpeta de entrada de un perfil hacia su carpeta de salida.</summary>
public static class ProcesadorDePerfil
{
    /// <summary>El resultado conserva el nombre del archivo de entrada.</summary>
    public static string RutaSalida(Perfil perfil, string archivoEntrada) =>
        Path.Combine(perfil.CarpetaSalida, Path.GetFileName(archivoEntrada));

    /// <summary>
    /// Un archivo está pendiente si todavía no tiene resultado o si cambió después del último resultado.
    /// Así el barrido al iniciar el servicio no repite lo ya procesado.
    /// </summary>
    public static bool EstaPendiente(Perfil perfil, string archivoEntrada)
    {
        var salida = RutaSalida(perfil, archivoEntrada);
        if (!File.Exists(salida)) return true;
        return File.GetLastWriteTimeUtc(archivoEntrada) > File.GetLastWriteTimeUtc(salida);
    }

    public static IEnumerable<string> ArchivosXml(Perfil perfil) =>
        Directory.Exists(perfil.CarpetaEntrada)
            ? Directory.EnumerateFiles(perfil.CarpetaEntrada, "*.xml", SearchOption.TopDirectoryOnly)
            : [];

    /// <summary>Procesa la carpeta entera. Con <paramref name="soloPendientes"/> saltea lo que ya tiene resultado al día.</summary>
    public static ResultadoProceso ProcesarCarpeta(Perfil perfil, bool soloPendientes)
    {
        int procesados = 0, omitidos = 0, errores = 0, nodos = 0;
        if (!Directory.Exists(perfil.CarpetaEntrada))
        {
            Registro.Aviso($"[{perfil.Nombre}] No existe la carpeta de entrada.");
            return new ResultadoProceso(0, 0, 1, 0);
        }
        foreach (var archivo in ArchivosXml(perfil).ToList())
        {
            if (soloPendientes && !EstaPendiente(perfil, archivo))
            {
                omitidos++;
                continue;
            }
            var resultado = ProcesarArchivo(perfil, archivo);
            if (resultado is null) errores++;
            else
            {
                procesados++;
                nodos += resultado.Value;
            }
        }
        return new ResultadoProceso(procesados, omitidos, errores, nodos);
    }

    /// <summary>Procesa un archivo y lo anota en el registro. Devuelve los nodos quitados, o null si falló.</summary>
    public static int? ProcesarArchivo(Perfil perfil, string archivo)
    {
        try
        {
            var quitados = QuitadorDeNodos.ProcesarArchivo(archivo, RutaSalida(perfil, archivo), perfil.XPaths);
            Registro.Info($"[{perfil.Nombre}] {Path.GetFileName(archivo)}: {quitados} nodo(s) quitado(s).");
            return quitados;
        }
        catch (Exception ex)
        {
            Registro.Error($"[{perfil.Nombre}] {Path.GetFileName(archivo)}: {ex.Message}");
            return null;
        }
    }
}
