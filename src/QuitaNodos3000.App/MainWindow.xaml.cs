using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using QuitaNodos3000.Nucleo;
using Wpf.Ui.Controls;

namespace QuitaNodos3000.App;

public partial class MainWindow : FluentWindow, INotifyPropertyChanged
{
    private readonly DispatcherTimer temporizador = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly List<NodoVista> nodosEjemplo = [];
    private PerfilVista? seleccionado;
    private bool hayCambios;
    private bool ocupado;
    private string ultimaActividad = "";
    private AvisoDeVersion? versionNueva;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        Wpf.Ui.Appearance.SystemThemeWatcher.Watch(this);

        CargarPerfiles();
        Perfiles.CollectionChanged += (_, _) => ActualizarVista();
        Seleccionado = Perfiles.FirstOrDefault();
        ActualizarVista();

        temporizador.Tick += (_, _) => Refrescar();
        temporizador.Start();
        Refrescar();
        Closing += AlCerrar;
        Loaded += async (_, _) => await BuscarVersionNuevaAsync();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<PerfilVista> Perfiles { get; } = [];

    public PerfilVista? Seleccionado
    {
        get => seleccionado;
        set
        {
            if (seleccionado == value) return;
            if (seleccionado is not null) seleccionado.XPaths.CollectionChanged -= XPathsCambiaron;
            seleccionado = value;
            if (seleccionado is not null) seleccionado.XPaths.CollectionChanged += XPathsCambiaron;
            Avisar();
            SincronizarArbol();
            ActualizarVista();
        }
    }

    private void Avisar([CallerMemberName] string? propiedad = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propiedad));

    // ---------- Perfiles ----------

    private void CargarPerfiles()
    {
        ConfiguracionApp configuracion;
        try
        {
            configuracion = AlmacenConfiguracion.Cargar();
        }
        catch (Exception ex)
        {
            MostrarAviso("No se pudo leer la configuración", ex.Message, InfoBarSeverity.Error);
            configuracion = new ConfiguracionApp();
        }

        // Si viene de la versión 1, se trae el configuracion.xml que quedó junto al ejecutable.
        var rutaVieja = Path.Combine(AppContext.BaseDirectory, MigradorConfiguracionVieja.NombreArchivoViejo);
        if (MigradorConfiguracionVieja.MigrarSiHaceFalta(configuracion, rutaVieja))
        {
            try
            {
                AlmacenConfiguracion.Guardar(configuracion);
                Registro.Info("Se migró la configuración de la versión 1 a un perfil.");
                MostrarAviso("Configuración anterior importada",
                    "Se creó el perfil «Configuración anterior» con tus carpetas y XPath. Está desactivado: revisalo y activalo.",
                    InfoBarSeverity.Informational);
            }
            catch (Exception ex)
            {
                MostrarAviso("No se pudo guardar la configuración importada", ex.Message, InfoBarSeverity.Warning);
            }
        }

        foreach (var perfil in configuracion.Perfiles) Agregar(new PerfilVista(perfil));
    }

    private void Agregar(PerfilVista perfil)
    {
        perfil.AlModificar += () => MarcarCambios(true);
        Perfiles.Add(perfil);
    }

    private void Nuevo_Click(object sender, RoutedEventArgs e)
    {
        var perfil = new PerfilVista(new Perfil { Nombre = $"Perfil {Perfiles.Count + 1}" });
        Agregar(perfil);
        Seleccionado = perfil;
        MarcarCambios(true);
        campoNombre.Focus();
        campoNombre.SelectAll();
    }

    private async void Borrar_Click(object sender, RoutedEventArgs e)
    {
        if (seleccionado is null) return;
        var confirmacion = new Wpf.Ui.Controls.MessageBox
        {
            Title = "Borrar perfil",
            Content = $"¿Borrar el perfil «{seleccionado.Nombre}»? Los archivos de las carpetas no se tocan.",
            PrimaryButtonText = "Borrar",
            CloseButtonText = "Cancelar",
        };
        if (await confirmacion.ShowDialogAsync() != Wpf.Ui.Controls.MessageBoxResult.Primary) return;

        var indice = Perfiles.IndexOf(seleccionado);
        Perfiles.Remove(seleccionado);
        Seleccionado = Perfiles.Count == 0 ? null : Perfiles[Math.Min(indice, Perfiles.Count - 1)];
        Guardar(); // borrar se guarda enseguida para que el servicio deje de vigilarlo
    }

    private void Guardar_Click(object sender, RoutedEventArgs e) => Guardar();

    private bool Guardar()
    {
        var perfiles = Perfiles.Select(p => p.APerfil()).ToList();
        // Un perfil desactivado puede quedar a medias; uno activo tiene que estar completo.
        foreach (var perfil in perfiles.Where(p => p.Activo))
        {
            var errores = perfil.Validar();
            if (errores.Count > 0)
            {
                Seleccionado = Perfiles.First(p => p.Id == perfil.Id);
                MostrarAviso($"Revisá «{perfil.Nombre}»", string.Join(" ", errores) +
                    " (o desactivalo para guardarlo así).", InfoBarSeverity.Warning);
                return false;
            }
        }

        try
        {
            AlmacenConfiguracion.Guardar(new ConfiguracionApp { Perfiles = perfiles });
        }
        catch (Exception ex)
        {
            MostrarAviso("No se pudo guardar", ex.Message, InfoBarSeverity.Error);
            return false;
        }
        MarcarCambios(false);
        var activos = perfiles.Count(p => p.Activo);
        MostrarAviso("Guardado", ServicioWindows.Estado() == EstadoServicio.EnMarcha
            ? $"El servicio ya está usando la configuración nueva ({activos} perfil(es) activo(s))."
            : $"{activos} perfil(es) activo(s). Instalá o iniciá el servicio para que se procesen solos.",
            InfoBarSeverity.Success);
        return true;
    }

    private async void Procesar_Click(object sender, RoutedEventArgs e)
    {
        if (seleccionado is null || ocupado) return;
        var perfil = seleccionado.APerfil();
        var errores = perfil.Validar();
        if (errores.Count > 0)
        {
            MostrarAviso("No se puede procesar", string.Join(" ", errores), InfoBarSeverity.Warning);
            return;
        }

        ocupado = true;
        botonProcesar.IsEnabled = false;
        try
        {
            var resultado = await Task.Run(() => ProcesadorDePerfil.ProcesarCarpeta(perfil, soloPendientes: false));
            var mensaje = $"{resultado.Procesados} archivo(s) procesado(s), {resultado.NodosQuitados} nodo(s) quitado(s)" +
                          (resultado.Errores > 0 ? $", {resultado.Errores} con error (ver Actividad)." : ".");
            MostrarAviso($"«{perfil.Nombre}» procesado", mensaje,
                resultado.Errores > 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success);
        }
        finally
        {
            ocupado = false;
            botonProcesar.IsEnabled = true;
            Refrescar();
        }
    }

    private void MarcarCambios(bool valor)
    {
        hayCambios = valor;
        textoCambios.Visibility = valor ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AlCerrar(object? sender, CancelEventArgs e)
    {
        if (!hayCambios) return;
        var respuesta = System.Windows.MessageBox.Show(this, "Hay cambios sin guardar. ¿Guardarlos antes de salir?",
            "Quita nodos 3000", System.Windows.MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
        if (respuesta == System.Windows.MessageBoxResult.Cancel || (respuesta == System.Windows.MessageBoxResult.Yes && !Guardar()))
            e.Cancel = true;
    }

    // ---------- Carpetas ----------

    private void ElegirEntrada_Click(object sender, RoutedEventArgs e)
    {
        if (seleccionado is not null && ElegirCarpeta(seleccionado.CarpetaEntrada, "Carpeta de entrada") is { } carpeta)
            seleccionado.CarpetaEntrada = carpeta;
    }

    private void ElegirSalida_Click(object sender, RoutedEventArgs e)
    {
        if (seleccionado is not null && ElegirCarpeta(seleccionado.CarpetaSalida, "Carpeta de salida") is { } carpeta)
            seleccionado.CarpetaSalida = carpeta;
    }

    /// <summary>Si se cancela, devuelve null y el campo queda como estaba.</summary>
    private string? ElegirCarpeta(string actual, string titulo)
    {
        var dialogo = new OpenFolderDialog { Title = titulo };
        if (Directory.Exists(actual)) dialogo.InitialDirectory = actual;
        return dialogo.ShowDialog(this) == true ? dialogo.FolderName : null;
    }

    // ---------- XPath ----------

    private void AgregarXPath_Click(object sender, RoutedEventArgs e) => AgregarXPathEscrito();

    private void CampoXPath_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) AgregarXPathEscrito();
    }

    private void AgregarXPathEscrito()
    {
        if (seleccionado is null) return;
        var xpath = campoXPath.Text.Trim();
        if (!QuitadorDeNodos.EsXPathValido(xpath, out var error))
        {
            MostrarAviso("XPath inválido", $"«{xpath}»: {error}", InfoBarSeverity.Warning);
            return;
        }
        if (!seleccionado.XPaths.Contains(xpath)) seleccionado.XPaths.Add(xpath);
        campoXPath.Clear();
    }

    private void QuitarXPath_Click(object sender, RoutedEventArgs e)
    {
        if (seleccionado is not null && sender is FrameworkElement { Tag: string xpath })
            seleccionado.XPaths.Remove(xpath);
    }

    private void XPathsCambiaron(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) =>
        SincronizarArbol();

    // ---------- XML de ejemplo ----------

    private void CargarEjemplo_Click(object sender, RoutedEventArgs e)
    {
        var dialogo = new OpenFileDialog
        {
            Title = "XML de ejemplo",
            Filter = "Archivos XML (*.xml)|*.xml|Todos los archivos (*.*)|*.*",
        };
        if (seleccionado is not null && Directory.Exists(seleccionado.CarpetaEntrada))
            dialogo.InitialDirectory = seleccionado.CarpetaEntrada;
        if (dialogo.ShowDialog(this) != true) return;
        CargarEjemplo(dialogo.FileName);
    }

    public void CargarEjemplo(string ruta)
    {
        NodoArbol raiz;
        try
        {
            raiz = ArbolXml.DesdeArchivo(ruta);
        }
        catch (Exception ex)
        {
            MostrarAviso("No se pudo leer el XML de ejemplo", ex.Message, InfoBarSeverity.Error);
            return;
        }

        nodosEjemplo.Clear();
        nodosEjemplo.Add(new NodoVista(raiz, AlMarcarNodo, esRaiz: true));
        arbolEjemplo.ItemsSource = null;
        arbolEjemplo.ItemsSource = nodosEjemplo;
        arbolEjemplo.Visibility = Visibility.Visible;
        var cantidad = ArbolXml.Recorrer(raiz).Count() - 1;
        textoEjemplo.Text = $"{Path.GetFileName(ruta)}: {cantidad} nodo(s) distintos. Marcá los que querés quitar; " +
                            "se agregan a la lista de arriba.";
        SincronizarArbol();
    }

    /// <summary>El árbol crece entero: la rueda del mouse mueve el panel de afuera, no el árbol.</summary>
    private void Arbol_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
        panelPerfil.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent });
    }

    private void AlMarcarNodo(NodoVista nodo, bool marcado)
    {
        if (seleccionado is null) return;
        if (marcado && !seleccionado.XPaths.Contains(nodo.XPath)) seleccionado.XPaths.Add(nodo.XPath);
        if (!marcado) seleccionado.XPaths.Remove(nodo.XPath);
    }

    private void SincronizarArbol()
    {
        var xpaths = seleccionado?.XPaths.ToHashSet() ?? [];
        foreach (var nodo in nodosEjemplo) nodo.Sincronizar(xpaths);
    }

    // ---------- Servicio ----------

    private async void Instalar_Click(object sender, RoutedEventArgs e) => await AccionServicio(ServicioWindows.Instalar, "instalado e iniciado");
    private async void Desinstalar_Click(object sender, RoutedEventArgs e) => await AccionServicio(ServicioWindows.Desinstalar, "desinstalado");
    private async void Iniciar_Click(object sender, RoutedEventArgs e) => await AccionServicio(ServicioWindows.Iniciar, "iniciado");
    private async void Detener_Click(object sender, RoutedEventArgs e) => await AccionServicio(ServicioWindows.Detener, "detenido");

    private async Task AccionServicio(string accion, string hecho)
    {
        if (ocupado) return;
        if (accion is ServicioWindows.Instalar or ServicioWindows.Iniciar && hayCambios && !Guardar()) return;
        ocupado = true;
        ActualizarBotonesServicio(EstadoServicio.Desconocido);
        textoEstado.Text = "Esperando permiso de Windows…";
        try
        {
            var error = await ServicioWindows.EjecutarElevadoAsync(accion);
            if (error is null) MostrarAviso("Servicio " + hecho, "", InfoBarSeverity.Success);
            else MostrarAviso("No se pudo completar la acción", error, InfoBarSeverity.Error);
        }
        finally
        {
            ocupado = false;
            Refrescar();
        }
    }

    // ---------- Versión nueva ----------

    /// <summary>Consulta en segundo plano, como mucho una vez por día. Si no hay nada nuevo o falla, no muestra nada.</summary>
    private async Task BuscarVersionNuevaAsync()
    {
        var instalada = typeof(MainWindow).Assembly.GetName().Version!;
        versionNueva = await Task.Run(() => Actualizaciones.BuscarAsync(instalada, DateOnly.FromDateTime(DateTime.Now),
            RutasApp.ArchivoActualizaciones, () => Actualizaciones.ConsultarAsync()));
        if (versionNueva is null) return;
        tituloVersion.Text = $"Hay una versión nueva: {versionNueva.Etiqueta}";
        detalleVersion.Text = $"Tenés la v{instalada.ToString(3)}. La descarga se abre en el navegador; nada se instala solo.";
        avisoVersion.Visibility = Visibility.Visible;
    }

    private void DescargarVersion_Click(object sender, RoutedEventArgs e)
    {
        if (versionNueva is null) return;
        try
        {
            using var navegador = Process.Start(new ProcessStartInfo(versionNueva.Pagina) { UseShellExecute = true });
            avisoVersion.Visibility = Visibility.Collapsed;
        }
        catch (Exception)
        {
            MostrarAviso("No se pudo abrir el navegador", $"La versión nueva está en {versionNueva.Pagina}", InfoBarSeverity.Warning);
        }
    }

    private void AhoraNo_Click(object sender, RoutedEventArgs e)
    {
        if (versionNueva is not null) Actualizaciones.Descartar(versionNueva, RutasApp.ArchivoActualizaciones);
        avisoVersion.Visibility = Visibility.Collapsed;
    }

    private void AcercaDe_Click(object sender, RoutedEventArgs e) => new AcercaDe { Owner = this }.ShowDialog();

    // ---------- Vista ----------

    private void Refrescar()
    {
        if (!ocupado)
        {
            var estado = ServicioWindows.Estado();
            (textoEstado.Text, puntoEstado.Fill) = estado switch
            {
                EstadoServicio.EnMarcha => ("En marcha", Brushes.SeaGreen),
                EstadoServicio.Detenido => ("Detenido", Brushes.IndianRed),
                EstadoServicio.NoInstalado => ("No instalado", Brushes.Gray),
                EstadoServicio.Iniciando => ("Iniciando…", Brushes.Goldenrod),
                EstadoServicio.Deteniendo => ("Deteniendo…", Brushes.Goldenrod),
                _ => ("Desconocido", Brushes.Gray),
            };
            ActualizarBotonesServicio(estado);
        }

        var actividad = string.Join(Environment.NewLine, Registro.Ultimas(40).Reverse());
        if (actividad != ultimaActividad)
        {
            ultimaActividad = actividad;
            textoActividad.Text = actividad.Length > 0 ? actividad : "Sin actividad todavía.";
        }
    }

    private void ActualizarBotonesServicio(EstadoServicio estado)
    {
        var libre = !ocupado;
        botonInstalar.IsEnabled = libre && estado == EstadoServicio.NoInstalado;
        botonDesinstalar.IsEnabled = libre && estado is EstadoServicio.Detenido or EstadoServicio.EnMarcha;
        botonIniciar.IsEnabled = libre && estado == EstadoServicio.Detenido;
        botonDetener.IsEnabled = libre && estado == EstadoServicio.EnMarcha;
        if (estado == EstadoServicio.NoInstalado && !File.Exists(ServicioWindows.RutaExeServicio))
        {
            botonInstalar.IsEnabled = false;
            textoAyudaServicio.Text = "No se encontró el servicio junto a la app (carpeta «servicio»). Usá la versión publicada.";
        }
    }

    private void ActualizarVista()
    {
        var hayPerfil = seleccionado is not null;
        panelPerfil.Visibility = hayPerfil ? Visibility.Visible : Visibility.Collapsed;
        textoSinSeleccion.Visibility = hayPerfil ? Visibility.Collapsed : Visibility.Visible;
        botonGuardar.IsEnabled = true;
        botonProcesar.IsEnabled = hayPerfil;
        botonBorrar.IsEnabled = hayPerfil;
        textoSinPerfiles.Visibility = Perfiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void MostrarAviso(string titulo, string mensaje, InfoBarSeverity severidad)
    {
        aviso.Title = titulo;
        aviso.Message = mensaje;
        aviso.Severity = severidad;
        aviso.IsOpen = true;
    }
}
