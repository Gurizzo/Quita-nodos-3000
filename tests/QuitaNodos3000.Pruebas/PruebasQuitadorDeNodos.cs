using System.Xml;
using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.Pruebas;

[TestClass]
public sealed class PruebasQuitadorDeNodos
{
    private static XmlDocument Documento(string xml)
    {
        var documento = new XmlDocument();
        documento.LoadXml(xml);
        return documento;
    }

    [TestMethod]
    public void QuitaTodosLosNodosQueSeleccionaElXPath()
    {
        var documento = Documento(CarpetaDePrueba.PedidoDeEjemplo);

        var quitados = QuitadorDeNodos.QuitarNodos(documento, ["//notaInterna"]);

        Assert.AreEqual(3, quitados);
        Assert.IsEmpty(documento.SelectNodes("//notaInterna")!.Cast<System.Xml.XmlNode>());
        Assert.HasCount(2, documento.SelectNodes("//item")!.Cast<System.Xml.XmlNode>(), "Los demás nodos quedan");
    }

    [TestMethod]
    public void QuitaAtributos()
    {
        var documento = Documento(CarpetaDePrueba.PedidoDeEjemplo);

        var quitados = QuitadorDeNodos.QuitarNodos(documento, ["/pedido/@interno", "//item/@codigo"]);

        Assert.AreEqual(3, quitados);
        Assert.IsNull(documento.DocumentElement!.Attributes["interno"]);
        Assert.IsNotNull(documento.DocumentElement.Attributes["numero"]);
        Assert.IsEmpty(documento.SelectNodes("//@codigo")!.Cast<System.Xml.XmlNode>());
    }

    [TestMethod]
    public void NoQuitaElElementoRaiz()
    {
        var documento = Documento(CarpetaDePrueba.PedidoDeEjemplo);

        QuitadorDeNodos.QuitarNodos(documento, ["/pedido"]);

        Assert.IsNotNull(documento.DocumentElement);
    }

    [TestMethod]
    public void AplicaVariosXPathEnOrden()
    {
        var documento = Documento(CarpetaDePrueba.PedidoDeEjemplo);

        QuitadorDeNodos.QuitarNodos(documento, ["/pedido/direccion", "//item[@codigo='B2']"]);

        Assert.IsNull(documento.SelectSingleNode("/pedido/direccion"));
        Assert.HasCount(1, documento.SelectNodes("//item")!.Cast<System.Xml.XmlNode>());
    }

    [TestMethod]
    [DataRow("//notaInterna", true)]
    [DataRow("/pedido/@numero", true)]
    [DataRow("", false)]
    [DataRow("//[", false)]
    [DataRow("count(//item)", false)]
    public void ValidaXPath(string xpath, bool esperado)
    {
        Assert.AreEqual(esperado, QuitadorDeNodos.EsXPathValido(xpath, out _));
    }

    [TestMethod]
    public void ProcesarArchivoNoTocaElOriginalYConservaElNombre()
    {
        using var carpeta = new CarpetaDePrueba();
        var entrada = carpeta.CrearXml("pedido-1001.xml");
        var antes = File.ReadAllBytes(entrada);
        var salida = Path.Combine(carpeta.Salida, "pedido-1001.xml");

        QuitadorDeNodos.ProcesarArchivo(entrada, salida, ["//notaInterna"]);

        CollectionAssert.AreEqual(antes, File.ReadAllBytes(entrada));
        Assert.IsTrue(File.Exists(salida));
        Assert.DoesNotContain("notaInterna", File.ReadAllText(salida));
        Assert.IsFalse(File.Exists(salida + ".tmp"));
    }

    [TestMethod]
    public void NoResuelveEntidadesExternas()
    {
        using var carpeta = new CarpetaDePrueba();
        var secreto = Path.Combine(carpeta.Raiz, "secreto.txt");
        File.WriteAllText(secreto, "NO-DEBE-APARECER");
        var entrada = carpeta.CrearXml("xxe.xml",
            $"""<?xml version="1.0"?><!DOCTYPE r [<!ENTITY x SYSTEM "file:///{secreto.Replace('\\', '/')}">]><r><a>&x;</a></r>""");
        var salida = Path.Combine(carpeta.Salida, "xxe.xml");

        try
        {
            QuitadorDeNodos.ProcesarArchivo(entrada, salida, ["//b"]);
        }
        catch (XmlException)
        {
            return; // rechazarlo también está bien
        }
        Assert.DoesNotContain("NO-DEBE-APARECER", File.ReadAllText(salida));
    }
}
