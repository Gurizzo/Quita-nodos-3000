using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.Pruebas;

[TestClass]
public sealed class PruebasVigilante
{
    private static string Salida(CarpetaDePrueba carpeta, string nombre) => Path.Combine(carpeta.Salida, nombre);

    [TestMethod]
    public void EnModoEventoProcesaLoQueLlega()
    {
        using var carpeta = new CarpetaDePrueba();
        using var vigilante = new VigilanteDePerfil(carpeta.NuevoPerfil(), esperaSinCambios: TimeSpan.FromMilliseconds(200));
        vigilante.Iniciar();
        Thread.Sleep(500);

        carpeta.CrearXml("nuevo.xml");

        Assert.IsTrue(CarpetaDePrueba.Esperar(() => File.Exists(Salida(carpeta, "nuevo.xml"))));
        Assert.DoesNotContain("notaInterna", File.ReadAllText(Salida(carpeta, "nuevo.xml")));
    }

    [TestMethod]
    public void AlArrancarProcesaLoQueLlegoMientrasEstabaApagado()
    {
        using var carpeta = new CarpetaDePrueba();
        carpeta.CrearXml("viejo.xml");
        using var vigilante = new VigilanteDePerfil(carpeta.NuevoPerfil());

        vigilante.Iniciar();

        Assert.IsTrue(CarpetaDePrueba.Esperar(() => File.Exists(Salida(carpeta, "viejo.xml"))));
    }

    [TestMethod]
    public void EsperaAQueElArchivoTermineDeEscribirse()
    {
        using var carpeta = new CarpetaDePrueba();
        using var vigilante = new VigilanteDePerfil(carpeta.NuevoPerfil(), esperaSinCambios: TimeSpan.FromMilliseconds(200));
        vigilante.Iniciar();
        Thread.Sleep(500);

        var ruta = Path.Combine(carpeta.Entrada, "lento.xml");
        using (var escritor = new StreamWriter(new FileStream(ruta, FileMode.Create, FileAccess.Write, FileShare.None)))
        {
            escritor.Write(CarpetaDePrueba.PedidoDeEjemplo[..40]);
            escritor.Flush();
            Thread.Sleep(2500); // otro programa todavía lo tiene abierto
            Assert.IsFalse(File.Exists(Salida(carpeta, "lento.xml")), "No se procesa mientras está bloqueado");
            escritor.Write(CarpetaDePrueba.PedidoDeEjemplo[40..]);
        }

        Assert.IsTrue(CarpetaDePrueba.Esperar(() => File.Exists(Salida(carpeta, "lento.xml"))));
        Assert.DoesNotContain("notaInterna", File.ReadAllText(Salida(carpeta, "lento.xml")));
    }

    [TestMethod]
    public void EnModoPorMinutosProcesaEnCadaVuelta()
    {
        using var carpeta = new CarpetaDePrueba();
        using var vigilante = new VigilanteDePerfil(carpeta.NuevoPerfil(ModoProceso.CadaNMinutos), intervalo: TimeSpan.FromMilliseconds(700));
        vigilante.Iniciar();
        Thread.Sleep(300);

        carpeta.CrearXml("periodico.xml");

        Assert.IsTrue(CarpetaDePrueba.Esperar(() => File.Exists(Salida(carpeta, "periodico.xml")), 5000));
    }

    [TestMethod]
    public void ElCoordinadorRecargaCuandoCambiaLaConfiguracion()
    {
        using var carpeta = new CarpetaDePrueba();
        var perfil = carpeta.NuevoPerfil();
        perfil.Nombre = "Uno";
        var configuracion = new ConfiguracionApp { Perfiles = [perfil] };
        AlmacenConfiguracion.Guardar(configuracion);

        using var coordinador = new CoordinadorDePerfiles(RutasApp.ArchivoPerfiles);
        coordinador.Iniciar(TimeSpan.FromMilliseconds(200));
        CollectionAssert.AreEqual(new[] { "Uno" }, coordinador.PerfilesVigilados.ToArray());

        var segundo = carpeta.NuevoPerfil();
        segundo.Nombre = "Dos";
        segundo.CarpetaSalida = Path.Combine(carpeta.Raiz, "salida2");
        perfil.Activo = false;
        configuracion.Perfiles.Add(segundo);
        AlmacenConfiguracion.Guardar(configuracion);

        Assert.IsTrue(CarpetaDePrueba.Esperar(() => coordinador.PerfilesVigilados.SequenceEqual(["Dos"]), 5000));
    }

    [TestMethod]
    public void ElCoordinadorIgnoraPerfilesInvalidos()
    {
        using var carpeta = new CarpetaDePrueba();
        var invalido = carpeta.NuevoPerfil();
        invalido.XPaths = [];
        AlmacenConfiguracion.Guardar(new ConfiguracionApp { Perfiles = [invalido] });

        using var coordinador = new CoordinadorDePerfiles(RutasApp.ArchivoPerfiles);
        coordinador.Iniciar();

        Assert.IsEmpty(coordinador.PerfilesVigilados);
        StringAssert.Contains(string.Join("\n", Registro.Ultimas(5)), "No se vigila");
    }
}
