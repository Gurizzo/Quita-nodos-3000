using System.Xml;

namespace QuitaNodos3000.Nucleo;

/// <summary>Convierte el configuracion.xml de la versión 1 (carpetas y XPath) en un perfil.</summary>
public static class MigradorConfiguracionVieja
{
    public const string NombreArchivoViejo = "configuracion.xml";

    /// <summary>Lee el archivo viejo. Devuelve null si no existe o no tiene el formato esperado.</summary>
    public static Perfil? Leer(string ruta)
    {
        if (!File.Exists(ruta)) return null;
        try
        {
            var documento = QuitadorDeNodos.CargarXml(ruta);
            var raiz = documento.DocumentElement;
            if (raiz is null || raiz.Name != "Configuracion") return null;

            var xpaths = new List<string>();
            foreach (var nodo in raiz.ChildNodes.OfType<XmlElement>().Where(e => e.Name == "Xpaths"))
            {
                // XmlSerializer guarda la lista como <Xpaths>valor</Xpaths> repetido;
                // se acepta también la forma anidada <Xpaths><string>valor</string></Xpaths>.
                var internos = nodo.ChildNodes.OfType<XmlElement>().ToList();
                if (internos.Count == 0) xpaths.Add(nodo.InnerText.Trim());
                else xpaths.AddRange(internos.Select(i => i.InnerText.Trim()));
            }

            return new Perfil
            {
                Nombre = "Configuración anterior",
                CarpetaEntrada = raiz["DirectorioInicio"]?.InnerText.Trim() ?? "",
                CarpetaSalida = raiz["DirectorioFinal"]?.InnerText.Trim() ?? "",
                XPaths = xpaths.Where(x => x.Length > 0).Distinct().ToList(),
                // Queda apagado hasta que la persona lo revise: antes solo se procesaba a mano.
                Activo = false,
            };
        }
        catch (XmlException)
        {
            return null;
        }
    }

    /// <summary>
    /// Si todavía no hay perfiles y existe la configuración vieja, la agrega como primer perfil.
    /// Devuelve true si migró algo.
    /// </summary>
    public static bool MigrarSiHaceFalta(ConfiguracionApp configuracion, string rutaVieja)
    {
        if (configuracion.Perfiles.Count > 0) return false;
        var perfil = Leer(rutaVieja);
        if (perfil is null) return false;
        configuracion.Perfiles.Add(perfil);
        return true;
    }
}
