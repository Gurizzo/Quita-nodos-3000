using System.Xml;
using System.Xml.Serialization;
using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.Pruebas;

[TestClass]
public sealed class PruebasArbolYMigracion
{
    [TestMethod]
    public void ElArbolJuntaLosElementosRepetidos()
    {
        var documento = new XmlDocument();
        documento.LoadXml(CarpetaDePrueba.PedidoDeEjemplo);

        var raiz = ArbolXml.Construir(documento);

        Assert.AreEqual("/pedido", raiz.XPath);
        var item = raiz.Hijos.Single(h => h.Nombre == "item");
        Assert.AreEqual(2, item.Cantidad);
        Assert.AreEqual("/pedido/item/notaInterna", item.Hijos.Single(h => h.Nombre == "notaInterna").XPath);
        Assert.AreEqual("/pedido/item/@codigo", item.Hijos.Single(h => h.EsAtributo).XPath);
        Assert.AreEqual("Calle Ejemplo 1234", raiz.Hijos.Single(h => h.Nombre == "direccion").Ejemplo);
    }

    [TestMethod]
    public void LosXPathDelArbolQuitanLoQueSeEligio()
    {
        var documento = new XmlDocument();
        documento.LoadXml(CarpetaDePrueba.PedidoDeEjemplo);
        var raiz = ArbolXml.Construir(documento);
        var elegidos = ArbolXml.Recorrer(raiz).Where(n => n.Nombre is "notaInterna" or "@codigo").Select(n => n.XPath).ToList();

        QuitadorDeNodos.QuitarNodos(documento, elegidos);

        Assert.IsEmpty(documento.SelectNodes("//notaInterna")!.Cast<System.Xml.XmlNode>());
        Assert.IsEmpty(documento.SelectNodes("//@codigo")!.Cast<System.Xml.XmlNode>());
        Assert.HasCount(2, documento.SelectNodes("//item/nombre")!.Cast<System.Xml.XmlNode>());
    }

    [TestMethod]
    public void ConEspacioDeNombresElXPathFuncionaSinPrefijos()
    {
        var documento = new XmlDocument();
        documento.LoadXml("""<f:factura xmlns:f="urn:ejemplo"><f:linea><f:nota>x</f:nota></f:linea></f:factura>""");
        var nota = ArbolXml.Recorrer(ArbolXml.Construir(documento)).Single(n => n.Nombre == "f:nota");

        Assert.IsTrue(QuitadorDeNodos.EsXPathValido(nota.XPath, out _));
        Assert.AreEqual(1, QuitadorDeNodos.QuitarNodos(documento, [nota.XPath]));
        Assert.IsTrue(ArbolXml.Recorrer(ArbolXml.Construir(documento)).All(n => n.Nombre != "xmlns:f"));
    }

    // Copia de la clase de la versión 1, para generar el archivo viejo con el mismo XmlSerializer.
    [XmlRoot(ElementName = "Configuracion")]
    public class ConfiguracionV1
    {
        [XmlElement(ElementName = "DirectorioInicio")] public string DirectorioInicio { get; set; } = "";
        [XmlElement(ElementName = "DirectorioFinal")] public string DirectorioFinal { get; set; } = "";
        [XmlElement(ElementName = "Xpaths")] public List<string> Xpaths { get; set; } = [];
    }

    [TestMethod]
    public void MigraLaConfiguracionDeLaVersion1()
    {
        using var carpeta = new CarpetaDePrueba();
        var rutaVieja = Path.Combine(carpeta.Raiz, MigradorConfiguracionVieja.NombreArchivoViejo);
        using (var fs = File.Create(rutaVieja))
            new XmlSerializer(typeof(ConfiguracionV1)).Serialize(fs, new ConfiguracionV1
            {
                DirectorioInicio = carpeta.Entrada,
                DirectorioFinal = carpeta.Salida,
                Xpaths = ["//notaInterna", "/pedido/direccion"],
            });
        var configuracion = new ConfiguracionApp();

        Assert.IsTrue(MigradorConfiguracionVieja.MigrarSiHaceFalta(configuracion, rutaVieja));

        var perfil = configuracion.Perfiles.Single();
        Assert.AreEqual(carpeta.Entrada, perfil.CarpetaEntrada);
        Assert.AreEqual(carpeta.Salida, perfil.CarpetaSalida);
        CollectionAssert.AreEqual(new[] { "//notaInterna", "/pedido/direccion" }, perfil.XPaths);
        Assert.IsFalse(perfil.Activo, "Queda apagado hasta revisarlo");
    }

    [TestMethod]
    public void NoMigraSiYaHayPerfilesOSiNoHayArchivo()
    {
        using var carpeta = new CarpetaDePrueba();
        var conPerfil = new ConfiguracionApp { Perfiles = [carpeta.NuevoPerfil()] };

        Assert.IsFalse(MigradorConfiguracionVieja.MigrarSiHaceFalta(conPerfil, Path.Combine(carpeta.Raiz, "no-existe.xml")));
        Assert.IsFalse(MigradorConfiguracionVieja.MigrarSiHaceFalta(new ConfiguracionApp(), Path.Combine(carpeta.Raiz, "no-existe.xml")));
    }
}
