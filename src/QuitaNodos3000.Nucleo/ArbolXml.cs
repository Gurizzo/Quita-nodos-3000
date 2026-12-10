using System.Xml;

namespace QuitaNodos3000.Nucleo;

/// <summary>Un nodo del árbol armado a partir de un XML de ejemplo.</summary>
public sealed class NodoArbol
{
    public required string Nombre { get; init; }
    /// <summary>XPath absoluto que selecciona este nodo en cualquier XML con la misma estructura.</summary>
    public required string XPath { get; init; }
    public bool EsAtributo { get; init; }
    /// <summary>Cuántas veces aparece en el ejemplo.</summary>
    public int Cantidad { get; set; }
    /// <summary>Primer valor de texto que se vio (recortado), para reconocer el nodo.</summary>
    public string? Ejemplo { get; set; }
    public List<NodoArbol> Hijos { get; } = [];
}

/// <summary>
/// Arma el árbol de nodos de un XML de ejemplo. Los elementos repetidos con el mismo camino se
/// juntan en uno solo (con su cantidad), así cada casilla corresponde a un XPath.
/// </summary>
public static class ArbolXml
{
    private const int LargoEjemplo = 40;

    public static NodoArbol DesdeArchivo(string ruta) => Construir(QuitadorDeNodos.CargarXml(ruta));

    public static NodoArbol Construir(XmlDocument documento)
    {
        var raiz = documento.DocumentElement ?? throw new InvalidOperationException("El XML no tiene elemento raíz.");
        var nodo = NuevoElemento(raiz, "");
        Agregar(nodo, raiz);
        return nodo;
    }

    /// <summary>Recorre el árbol entero (útil para buscar y para marcar casillas).</summary>
    public static IEnumerable<NodoArbol> Recorrer(NodoArbol nodo)
    {
        yield return nodo;
        foreach (var hijo in nodo.Hijos)
            foreach (var descendiente in Recorrer(hijo))
                yield return descendiente;
    }

    private static void Agregar(NodoArbol destino, XmlElement elemento)
    {
        destino.Cantidad++;
        if (destino.Ejemplo is null && elemento.HasChildNodes && elemento.ChildNodes.Cast<XmlNode>().All(n => n is XmlText or XmlCDataSection or XmlWhitespace or XmlSignificantWhitespace))
            destino.Ejemplo = Recortar(elemento.InnerText);

        foreach (XmlAttribute atributo in elemento.Attributes)
        {
            if (atributo.Prefix == "xmlns" || atributo.Name == "xmlns") continue; // declaraciones de espacio de nombres
            var paso = PasoAtributo(atributo);
            var hijo = destino.Hijos.FirstOrDefault(h => h.EsAtributo && h.XPath.EndsWith("/" + paso, StringComparison.Ordinal));
            if (hijo is null)
            {
                hijo = new NodoArbol { Nombre = "@" + atributo.Name, XPath = destino.XPath + "/" + paso, EsAtributo = true };
                destino.Hijos.Add(hijo);
            }
            hijo.Cantidad++;
            hijo.Ejemplo ??= Recortar(atributo.Value);
        }

        foreach (var hijoXml in elemento.ChildNodes.OfType<XmlElement>())
        {
            var ruta = destino.XPath + "/" + PasoElemento(hijoXml);
            var hijo = destino.Hijos.FirstOrDefault(h => !h.EsAtributo && h.XPath == ruta);
            if (hijo is null)
            {
                hijo = NuevoElemento(hijoXml, destino.XPath);
                destino.Hijos.Add(hijo);
            }
            Agregar(hijo, hijoXml);
        }
    }

    private static NodoArbol NuevoElemento(XmlElement elemento, string rutaPadre) =>
        new() { Nombre = elemento.Name, XPath = rutaPadre + "/" + PasoElemento(elemento) };

    /// <summary>Con espacio de nombres se usa local-name(), así el XPath funciona sin declarar prefijos.</summary>
    private static string PasoElemento(XmlElement elemento) =>
        string.IsNullOrEmpty(elemento.NamespaceURI)
            ? elemento.LocalName
            : $"*[local-name()='{elemento.LocalName}']";

    private static string PasoAtributo(XmlAttribute atributo) =>
        string.IsNullOrEmpty(atributo.NamespaceURI)
            ? "@" + atributo.LocalName
            : $"@*[local-name()='{atributo.LocalName}']";

    private static string? Recortar(string texto)
    {
        texto = string.Join(' ', texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (texto.Length == 0) return null;
        return texto.Length <= LargoEjemplo ? texto : texto[..LargoEjemplo] + "…";
    }
}
