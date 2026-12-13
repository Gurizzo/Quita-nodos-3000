using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;
using Wpf.Ui.Controls;

namespace QuitaNodos3000.App;

/// <summary>Nombre, versión, autor y créditos de lo que es de terceros.</summary>
public partial class AcercaDe : FluentWindow
{
    public AcercaDe()
    {
        InitializeComponent();
        Wpf.Ui.Appearance.SystemThemeWatcher.Watch(this);
        // La versión sale del ensamblado, no se escribe a mano.
        textoVersion.Text = $"Versión {typeof(AcercaDe).Assembly.GetName().Version!.ToString(3)}";
    }

    /// <summary>Los enlaces son fijos (están en el XAML) y se abren en el navegador.</summary>
    private void Enlace_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            using var navegador = Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception)
        {
            // Sin navegador configurado: la dirección queda a la vista en el enlace.
        }
    }

    private void Cerrar_Click(object sender, RoutedEventArgs e) => Close();
}
