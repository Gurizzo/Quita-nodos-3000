using System.Windows;
using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RutasApp.AplicarVariableDeEntorno();

        // "--servicio <accion> --resultado <archivo>": la misma app, abierta con UAC, instala o controla el servicio.
        if (e.Args.Length >= 2 && e.Args[0] == "--servicio")
        {
            var resultado = e.Args.Length >= 4 && e.Args[2] == "--resultado" ? e.Args[3] : null;
            Shutdown(ServicioWindows.EjecutarAccion(e.Args[1], resultado));
            return;
        }

        // Tema claro u oscuro y color de acento según Windows.
        Wpf.Ui.Appearance.ApplicationThemeManager.ApplySystemTheme(true);
        var ventana = new MainWindow();
        MainWindow = ventana;
        ventana.Show();
    }
}
