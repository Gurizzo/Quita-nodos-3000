using System.Text.Json.Serialization;

namespace QuitaNodos3000.Nucleo;

/// <summary>Cuándo procesa el servicio los archivos de un perfil.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ModoProceso>))]
public enum ModoProceso
{
    /// <summary>Apenas llega un archivo (FileSystemWatcher).</summary>
    AlLlegarArchivo,
    /// <summary>Cada N minutos revisa la carpeta.</summary>
    CadaNMinutos,
}

/// <summary>Una carpeta de entrada, una de salida y los nodos que hay que quitar.</summary>
public sealed class Perfil
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Nombre { get; set; } = "Nuevo perfil";
    public string CarpetaEntrada { get; set; } = "";
    public string CarpetaSalida { get; set; } = "";
    public List<string> XPaths { get; set; } = [];
    public bool Activo { get; set; } = true;
    public ModoProceso Modo { get; set; } = ModoProceso.AlLlegarArchivo;
    public int Minutos { get; set; } = 5;

    public const int MinutosMinimo = 1;
    public const int MinutosMaximo = 1440;

    public Perfil Clonar() => new()
    {
        Id = Id,
        Nombre = Nombre,
        CarpetaEntrada = CarpetaEntrada,
        CarpetaSalida = CarpetaSalida,
        XPaths = [.. XPaths],
        Activo = Activo,
        Modo = Modo,
        Minutos = Minutos,
    };

    /// <summary>Devuelve los problemas que impiden usar el perfil (vacío si está bien).</summary>
    public List<string> Validar()
    {
        var errores = new List<string>();
        if (string.IsNullOrWhiteSpace(Nombre)) errores.Add("Falta el nombre.");
        if (string.IsNullOrWhiteSpace(CarpetaEntrada)) errores.Add("Falta la carpeta de entrada.");
        if (string.IsNullOrWhiteSpace(CarpetaSalida)) errores.Add("Falta la carpeta de salida.");
        if (!string.IsNullOrWhiteSpace(CarpetaEntrada) && !string.IsNullOrWhiteSpace(CarpetaSalida) &&
            MismaCarpeta(CarpetaEntrada, CarpetaSalida))
            errores.Add("La carpeta de salida tiene que ser distinta de la de entrada.");
        if (XPaths.Count == 0) errores.Add("No hay nodos para quitar.");
        foreach (var xpath in XPaths)
            if (!QuitadorDeNodos.EsXPathValido(xpath, out var error))
                errores.Add($"XPath inválido \"{xpath}\": {error}");
        if (Modo == ModoProceso.CadaNMinutos && (Minutos < MinutosMinimo || Minutos > MinutosMaximo))
            errores.Add($"Los minutos tienen que estar entre {MinutosMinimo} y {MinutosMaximo}.");
        return errores;
    }

    private static bool MismaCarpeta(string a, string b)
    {
        try
        {
            return string.Equals(Path.GetFullPath(a).TrimEnd('\\', '/'), Path.GetFullPath(b).TrimEnd('\\', '/'),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>Lo que se guarda en perfiles.json.</summary>
public sealed class ConfiguracionApp
{
    public int Version { get; set; } = 1;
    public List<Perfil> Perfiles { get; set; } = [];
}
