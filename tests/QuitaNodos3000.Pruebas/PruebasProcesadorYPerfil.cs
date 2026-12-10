using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.Pruebas;

[TestClass]
public sealed class PruebasProcesadorYPerfil
{
    [TestMethod]
    public void ProcesaSoloLosXmlDeLaCarpeta()
    {
        using var carpeta = new CarpetaDePrueba();
        carpeta.CrearXml("a.xml");
        carpeta.CrearXml("b.xml");
        File.WriteAllText(Path.Combine(carpeta.Entrada, "leeme.txt"), "no es xml");

        var resultado = ProcesadorDePerfil.ProcesarCarpeta(carpeta.NuevoPerfil(), soloPendientes: false);

        Assert.AreEqual(2, resultado.Procesados);
        Assert.AreEqual(6, resultado.NodosQuitados);
        CollectionAssert.AreEquivalent(new[] { "a.xml", "b.xml" },
            Directory.GetFiles(carpeta.Salida).Select(Path.GetFileName).ToArray());
    }

    [TestMethod]
    public void ConSoloPendientesNoRepiteLoYaProcesado()
    {
        using var carpeta = new CarpetaDePrueba();
        var perfil = carpeta.NuevoPerfil();
        carpeta.CrearXml("a.xml");
        ProcesadorDePerfil.ProcesarCarpeta(perfil, soloPendientes: true);
        carpeta.CrearXml("b.xml");

        var resultado = ProcesadorDePerfil.ProcesarCarpeta(perfil, soloPendientes: true);

        Assert.AreEqual(1, resultado.Procesados);
        Assert.AreEqual(1, resultado.Omitidos);
    }

    [TestMethod]
    public void UnArchivoModificadoVuelveAQuedarPendiente()
    {
        using var carpeta = new CarpetaDePrueba();
        var perfil = carpeta.NuevoPerfil();
        var archivo = carpeta.CrearXml("a.xml");
        ProcesadorDePerfil.ProcesarCarpeta(perfil, soloPendientes: true);
        Assert.IsFalse(ProcesadorDePerfil.EstaPendiente(perfil, archivo));

        File.SetLastWriteTimeUtc(archivo, DateTime.UtcNow.AddMinutes(1));

        Assert.IsTrue(ProcesadorDePerfil.EstaPendiente(perfil, archivo));
    }

    [TestMethod]
    public void UnXmlRotoCuentaComoErrorYNoFrenaElResto()
    {
        using var carpeta = new CarpetaDePrueba();
        carpeta.CrearXml("roto.xml", "<pedido><sin-cerrar>");
        carpeta.CrearXml("bien.xml");

        var resultado = ProcesadorDePerfil.ProcesarCarpeta(carpeta.NuevoPerfil(), soloPendientes: false);

        Assert.AreEqual(1, resultado.Procesados);
        Assert.AreEqual(1, resultado.Errores);
        StringAssert.Contains(string.Join("\n", Registro.Ultimas(10)), "roto.xml");
    }

    [TestMethod]
    public void ValidarDetectaLosProblemas()
    {
        var perfil = new Perfil { Nombre = "", CarpetaEntrada = @"C:\datos", CarpetaSalida = @"C:\datos\", XPaths = ["//["], Modo = ModoProceso.CadaNMinutos, Minutos = 0 };

        var errores = perfil.Validar();

        Assert.HasCount(4, errores);
    }

    [TestMethod]
    public void UnPerfilCompletoEsValido()
    {
        using var carpeta = new CarpetaDePrueba();
        Assert.IsEmpty(carpeta.NuevoPerfil().Validar());
    }

    [TestMethod]
    public void LaConfiguracionSeGuardaYSeLeeIgual()
    {
        using var carpeta = new CarpetaDePrueba();
        var configuracion = new ConfiguracionApp { Perfiles = [carpeta.NuevoPerfil(ModoProceso.CadaNMinutos, "//a", "/b/@c")] };
        configuracion.Perfiles[0].Minutos = 15;

        AlmacenConfiguracion.Guardar(configuracion);
        var leida = AlmacenConfiguracion.Cargar();

        Assert.AreEqual(AlmacenConfiguracion.Serializar(configuracion), AlmacenConfiguracion.Serializar(leida));
        StringAssert.Contains(File.ReadAllText(RutasApp.ArchivoPerfiles), "\"CadaNMinutos\"");
    }

    [TestMethod]
    public void SinArchivoDeConfiguracionNoHayPerfiles()
    {
        using var carpeta = new CarpetaDePrueba();
        Assert.IsEmpty(AlmacenConfiguracion.Cargar().Perfiles);
    }
}
