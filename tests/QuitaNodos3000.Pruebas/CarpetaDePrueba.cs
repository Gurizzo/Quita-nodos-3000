using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.Pruebas;

/// <summary>Carpeta temporal con entrada, salida y datos propios; se borra al terminar.</summary>
public sealed class CarpetaDePrueba : IDisposable
{
    public string Raiz { get; } = Path.Combine(Path.GetTempPath(), "qn3000-pruebas", Guid.NewGuid().ToString("N"));
    public string Entrada => Path.Combine(Raiz, "entrada");
    public string Salida => Path.Combine(Raiz, "salida");
    public string Datos => Path.Combine(Raiz, "datos");

    public CarpetaDePrueba()
    {
        Directory.CreateDirectory(Entrada);
        Directory.CreateDirectory(Salida);
        Directory.CreateDirectory(Datos);
        RutasApp.UsarCarpetaDatos(Datos);
    }

    public const string PedidoDeEjemplo = """
        <?xml version="1.0" encoding="utf-8"?>
        <pedido numero="1001" interno="si">
          <cliente>Cliente Ejemplo</cliente>
          <direccion>Calle Ejemplo 1234</direccion>
          <item codigo="A1"><nombre>Yerba</nombre><notaInterna>no mostrar</notaInterna></item>
          <item codigo="B2"><nombre>Galletas</nombre><notaInterna>tampoco</notaInterna></item>
          <notaInterna>nota general</notaInterna>
        </pedido>
        """;

    public string CrearXml(string nombre, string contenido = PedidoDeEjemplo)
    {
        var ruta = Path.Combine(Entrada, nombre);
        File.WriteAllText(ruta, contenido);
        return ruta;
    }

    public Perfil NuevoPerfil(ModoProceso modo = ModoProceso.AlLlegarArchivo, params string[] xpaths) => new()
    {
        Nombre = "Prueba",
        CarpetaEntrada = Entrada,
        CarpetaSalida = Salida,
        XPaths = xpaths.Length > 0 ? [.. xpaths] : ["//notaInterna"],
        Modo = modo,
    };

    public static bool Esperar(Func<bool> condicion, int milisegundos = 10000)
    {
        var limite = DateTime.UtcNow.AddMilliseconds(milisegundos);
        while (DateTime.UtcNow < limite)
        {
            if (condicion()) return true;
            Thread.Sleep(100);
        }
        return condicion();
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Raiz, recursive: true);
        }
        catch
        {
            // Si algo quedó abierto, lo limpia el sistema con el resto de los temporales.
        }
    }
}
