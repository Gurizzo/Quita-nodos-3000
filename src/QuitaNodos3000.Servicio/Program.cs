using QuitaNodos3000.Nucleo;
using QuitaNodos3000.Servicio;

Registro.Origen = "servicio";
RutasApp.AplicarVariableDeEntorno();

// "--una-vez" procesa lo pendiente de todos los perfiles activos y termina (útil para probar).
if (args.Contains("--una-vez", StringComparer.OrdinalIgnoreCase))
{
    var errores = 0;
    foreach (var perfil in AlmacenConfiguracion.Cargar().Perfiles.Where(p => p.Activo && p.Validar().Count == 0))
        errores += ProcesadorDePerfil.ProcesarCarpeta(perfil, soloPendientes: true).Errores;
    return errores == 0 ? 0 : 1;
}

var constructor = Host.CreateApplicationBuilder(args);
constructor.Services.AddWindowsService(o => o.ServiceName = RutasApp.NombreServicio);
constructor.Services.AddHostedService<TrabajadorDePerfiles>();
constructor.Build().Run();
return 0;
