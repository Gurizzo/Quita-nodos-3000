using System.Collections.Concurrent;

namespace QuitaNodos3000.Nucleo;

/// <summary>
/// Vigila la carpeta de entrada de un perfil y procesa los XML que llegan.
/// <list type="bullet">
/// <item>Modo "al llegar un archivo": FileSystemWatcher; espera a que el archivo deje de cambiar y
/// a que se pueda abrir (reintentos si está bloqueado) antes de procesarlo.</item>
/// <item>Modo "cada N minutos": revisa la carpeta cada tanto y procesa lo pendiente.</item>
/// </list>
/// En los dos modos hace un barrido al arrancar, para lo que llegó mientras el servicio estaba apagado.
/// </summary>
public sealed class VigilanteDePerfil : IDisposable
{
    private readonly Perfil perfil;
    private readonly TimeSpan esperaSinCambios;
    private readonly TimeSpan intervalo;
    private readonly TimeSpan barridoDeSeguridad;
    private readonly ConcurrentDictionary<string, DateTime> pendientes = new(StringComparer.OrdinalIgnoreCase);
    private readonly CancellationTokenSource cancelacion = new();
    private FileSystemWatcher? vigilante;
    private volatile bool reiniciarVigilante;
    private Task? tarea;

    /// <param name="perfil">Perfil a vigilar (se copia).</param>
    /// <param name="esperaSinCambios">Cuánto tiempo sin eventos antes de procesar un archivo (por defecto 1 s).</param>
    /// <param name="intervalo">Reemplaza los minutos del perfil (solo para pruebas).</param>
    /// <param name="barridoDeSeguridad">En modo evento, cada cuánto revisa la carpeta por si se perdió un aviso (por defecto 5 min).</param>
    public VigilanteDePerfil(Perfil perfil, TimeSpan? esperaSinCambios = null, TimeSpan? intervalo = null,
        TimeSpan? barridoDeSeguridad = null)
    {
        this.perfil = perfil.Clonar();
        this.esperaSinCambios = esperaSinCambios ?? TimeSpan.FromSeconds(1);
        this.intervalo = intervalo ?? TimeSpan.FromMinutes(Math.Clamp(perfil.Minutos, Perfil.MinutosMinimo, Perfil.MinutosMaximo));
        this.barridoDeSeguridad = barridoDeSeguridad ?? TimeSpan.FromMinutes(5);
    }

    public Perfil Perfil => perfil;

    /// <summary>Cantidad de archivos procesados desde que arrancó (para pruebas y estado).</summary>
    public int Procesados => procesados;
    private int procesados;

    public void Iniciar()
    {
        if (tarea is not null) return;
        var modo = perfil.Modo == ModoProceso.AlLlegarArchivo ? "al llegar un archivo" : $"cada {intervalo.TotalMinutes:0.##} min";
        Registro.Info($"[{perfil.Nombre}] Vigilando la carpeta de entrada ({modo}).");
        tarea = Task.Run(() => perfil.Modo == ModoProceso.AlLlegarArchivo
            ? BucleEventosAsync(cancelacion.Token)
            : BuclePeriodicoAsync(cancelacion.Token));
    }

    private async Task BuclePeriodicoAsync(CancellationToken cancelacion)
    {
        Barrer();
        using var temporizador = new PeriodicTimer(intervalo);
        try
        {
            while (await temporizador.WaitForNextTickAsync(cancelacion))
                Barrer();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task BucleEventosAsync(CancellationToken cancelacion)
    {
        var proximoBarrido = DateTime.UtcNow; // barrido inicial
        try
        {
            while (!cancelacion.IsCancellationRequested)
            {
                if (vigilante is null || reiniciarVigilante)
                {
                    if (CrearVigilante()) proximoBarrido = DateTime.UtcNow; // al (re)crearlo puede haberse perdido algo
                }

                if (vigilante is not null && DateTime.UtcNow >= proximoBarrido)
                {
                    Barrer();
                    proximoBarrido = DateTime.UtcNow + barridoDeSeguridad;
                }

                var ahora = DateTime.UtcNow;
                foreach (var (ruta, ultimoEvento) in pendientes)
                {
                    if (ahora - ultimoEvento < esperaSinCambios) continue;
                    if (!pendientes.TryRemove(new KeyValuePair<string, DateTime>(ruta, ultimoEvento))) continue; // llegó otro evento
                    await ProcesarCuandoEsteListoAsync(ruta, cancelacion);
                }

                await Task.Delay(vigilante is null ? TimeSpan.FromSeconds(30) : TimeSpan.FromMilliseconds(200), cancelacion);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private bool CrearVigilante()
    {
        vigilante?.Dispose();
        vigilante = null;
        reiniciarVigilante = false;
        if (!Directory.Exists(perfil.CarpetaEntrada))
        {
            Registro.Aviso($"[{perfil.Nombre}] No existe la carpeta de entrada; se vuelve a probar en 30 s.");
            return false;
        }
        try
        {
            var nuevo = new FileSystemWatcher(perfil.CarpetaEntrada, "*.xml")
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                IncludeSubdirectories = false,
                InternalBufferSize = 64 * 1024,
            };
            nuevo.Created += (_, e) => Anotar(e.FullPath);
            nuevo.Changed += (_, e) => Anotar(e.FullPath);
            nuevo.Renamed += (_, e) => Anotar(e.FullPath);
            nuevo.Error += (_, e) =>
            {
                // Desborde del búfer o carpeta que desapareció: se recrea y se barre de nuevo.
                Registro.Aviso($"[{perfil.Nombre}] El vigilante de la carpeta falló ({e.GetException().Message}); se reinicia.");
                reiniciarVigilante = true;
            };
            nuevo.EnableRaisingEvents = true;
            vigilante = nuevo;
            return true;
        }
        catch (Exception ex)
        {
            Registro.Error($"[{perfil.Nombre}] No se pudo vigilar la carpeta de entrada: {ex.Message}");
            return false;
        }
    }

    private void Anotar(string ruta)
    {
        if (!ruta.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) return;
        pendientes[ruta] = DateTime.UtcNow;
    }

    private async Task ProcesarCuandoEsteListoAsync(string ruta, CancellationToken cancelacion)
    {
        if (!File.Exists(ruta)) return;
        if (!await EsperaDeArchivo.EsperarQueEsteListoAsync(ruta, 60, TimeSpan.FromSeconds(1), cancelacion))
        {
            if (File.Exists(ruta))
            {
                Registro.Aviso($"[{perfil.Nombre}] {Path.GetFileName(ruta)} sigue bloqueado; se reintenta en el próximo barrido.");
            }
            return;
        }
        if (ProcesadorDePerfil.ProcesarArchivo(perfil, ruta) is not null) Interlocked.Increment(ref procesados);
    }

    private void Barrer()
    {
        try
        {
            var resultado = ProcesadorDePerfil.ProcesarCarpeta(perfil, soloPendientes: true);
            Interlocked.Add(ref procesados, resultado.Procesados);
            if (resultado.Procesados > 0 || resultado.Errores > 0)
                Registro.Info($"[{perfil.Nombre}] Barrido: {resultado.Procesados} procesado(s), {resultado.Errores} con error.");
        }
        catch (Exception ex)
        {
            Registro.Error($"[{perfil.Nombre}] Falló el barrido: {ex.Message}");
        }
    }

    public void Dispose()
    {
        cancelacion.Cancel();
        try
        {
            tarea?.Wait(TimeSpan.FromSeconds(10));
        }
        catch (AggregateException)
        {
        }
        vigilante?.Dispose();
        cancelacion.Dispose();
    }
}
