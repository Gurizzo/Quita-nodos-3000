using System.Xml;
using System.Xml.XPath;

namespace QuitaNodos3000.Nucleo;

/// <summary>Quita de un XML todos los nodos que seleccionan una lista de XPath.</summary>
public static class QuitadorDeNodos
{
    public static bool EsXPathValido(string xpath, out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(xpath))
        {
            error = "está vacío";
            return false;
        }
        try
        {
            var expresion = XPathExpression.Compile(xpath);
            if (expresion.ReturnType != XPathResultType.NodeSet)
            {
                error = "no selecciona nodos";
                return false;
            }
            return true;
        }
        catch (XPathException ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>Quita del documento los nodos de cada XPath y devuelve cuántos quitó.</summary>
    public static int QuitarNodos(XmlDocument documento, IEnumerable<string> xpaths)
    {
        var quitados = 0;
        foreach (var xpath in xpaths)
        {
            if (string.IsNullOrWhiteSpace(xpath)) continue;
            var nodos = documento.SelectNodes(xpath);
            if (nodos is null) continue;
            // Se copian antes de quitar: la lista cambia al modificar el documento.
            foreach (var nodo in nodos.Cast<XmlNode>().ToList())
            {
                if (nodo is XmlAttribute atributo)
                {
                    if (atributo.OwnerElement is null) continue;
                    atributo.OwnerElement.Attributes.Remove(atributo);
                    quitados++;
                }
                else if (nodo.ParentNode is not null && nodo.ParentNode is not XmlDocument)
                {
                    nodo.ParentNode.RemoveChild(nodo);
                    quitados++;
                }
                // El elemento raíz no se quita: el resultado dejaría de ser un XML.
            }
        }
        return quitados;
    }

    /// <summary>Carga un XML sin resolver entidades externas ni DTD (seguro ante archivos de terceros).</summary>
    public static XmlDocument CargarXml(string ruta)
    {
        var configuracion = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,
            XmlResolver = null,
        };
        using var fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var lector = XmlReader.Create(fs, configuracion);
        var documento = new XmlDocument { XmlResolver = null };
        documento.Load(lector);
        return documento;
    }

    /// <summary>
    /// Procesa un archivo: lo carga, quita los nodos y guarda el resultado en <paramref name="rutaSalida"/>.
    /// Escribe primero un temporal y después lo renombra, para no dejar archivos a medias.
    /// </summary>
    public static int ProcesarArchivo(string rutaEntrada, string rutaSalida, IEnumerable<string> xpaths)
    {
        var documento = CargarXml(rutaEntrada);
        var quitados = QuitarNodos(documento, xpaths);
        Directory.CreateDirectory(Path.GetDirectoryName(rutaSalida)!);
        var temporal = rutaSalida + ".tmp";
        documento.Save(temporal);
        File.Move(temporal, rutaSalida, overwrite: true);
        return quitados;
    }
}
