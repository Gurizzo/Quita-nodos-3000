namespace QuitaNodos3000.Nucleo;

/// <summary>Espera a que otro programa termine de escribir un archivo antes de leerlo.</summary>
public static class EsperaDeArchivo
{
    /// <summary>
    /// Intenta abrir el archivo en modo exclusivo hasta que se pueda. Devuelve false si no existe
    /// o si sigue bloqueado después de todos los intentos.
    /// </summary>
    public static async Task<bool> EsperarQueEsteListoAsync(string ruta, int intentos, TimeSpan pausa, CancellationToken cancelacion = default)
    {
        for (var intento = 0; intento < intentos; intento++)
        {
            if (!File.Exists(ruta)) return false;
            try
            {
                using (new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                return true;
            }
            catch (IOException)
            {
                // Todavía lo están escribiendo.
            }
            catch (UnauthorizedAccessException)
            {
                // Puede pasar mientras se copia; se reintenta igual.
            }
            await Task.Delay(pausa, cancelacion);
        }
        return false;
    }
}
