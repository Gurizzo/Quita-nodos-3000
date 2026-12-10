namespace QuitaNodos3000.Nucleo;

/// <summary>
/// Arranca un <see cref="VigilanteDePerfil"/> por cada perfil activo y válido, y los recarga
/// cuando cambia perfiles.json (lo revisa cada 2 segundos).
/// </summary>
public sealed class CoordinadorDePerfiles : IDisposable
{
    private readonly string rutaConfiguracion;
    private readonly Func<Perfil, VigilanteDePerfil> crearVigilante;
    private readonly Dictionary<string, (string Firma, VigilanteDePerfil Vigilante)> activos = [];
    private readonly object candado = new();
    private Timer? temporizador;
    private (DateTime, long) ultimaVersion = (DateTime.MinValue, -1);

    public CoordinadorDePerfiles(string rutaConfiguracion, Func<Perfil, VigilanteDePerfil>? crearVigilante = null)
    {
        this.rutaConfiguracion = rutaConfiguracion;
        this.crearVigilante = crearVigilante ?? (p => new VigilanteDePerfil(p));
    }

    /// <summary>Nombres de los perfiles que se están vigilando ahora.</summary>
    public IReadOnlyList<string> PerfilesVigilados
    {
        get
        {
            lock (candado) return activos.Values.Select(a => a.Vigilante.Perfil.Nombre).OrderBy(n => n).ToList();
        }
    }

    public void Iniciar(TimeSpan? cadaCuantoRevisar = null)
    {
        RecargarSiCambio();
        var periodo = cadaCuantoRevisar ?? TimeSpan.FromSeconds(2);
        temporizador = new Timer(_ => RecargarSiCambio(), null, periodo, periodo);
    }

    /// <summary>Recarga la configuración si el archivo cambió desde la última vez.</summary>
    public void RecargarSiCambio()
    {
        lock (candado)
        {
            var info = new FileInfo(rutaConfiguracion);
            var version = info.Exists ? (info.LastWriteTimeUtc, info.Length) : (DateTime.MinValue, 0L);
            if (version == ultimaVersion) return;

            ConfiguracionApp configuracion;
            try
            {
                configuracion = AlmacenConfiguracion.Cargar(rutaConfiguracion);
            }
            catch (Exception ex)
            {
                Registro.Error($"No se pudo leer la configuración: {ex.Message}");
                return; // se reintenta en la próxima revisión
            }
            ultimaVersion = version;
            Aplicar(configuracion);
        }
    }

    private void Aplicar(ConfiguracionApp configuracion)
    {
        var deseados = new Dictionary<string, (string Firma, Perfil Perfil)>();
        foreach (var perfil in configuracion.Perfiles.Where(p => p.Activo))
        {
            var errores = perfil.Validar();
            if (errores.Count > 0)
            {
                Registro.Aviso($"[{perfil.Nombre}] No se vigila: {string.Join(" ", errores)}");
                continue;
            }
            deseados[perfil.Id] = (AlmacenConfiguracion.Serializar(new ConfiguracionApp { Perfiles = [perfil] }), perfil);
        }

        foreach (var id in activos.Keys.ToList())
        {
            if (deseados.TryGetValue(id, out var deseado) && deseado.Firma == activos[id].Firma) continue;
            Registro.Info($"[{activos[id].Vigilante.Perfil.Nombre}] Se deja de vigilar (cambió o se desactivó).");
            activos[id].Vigilante.Dispose();
            activos.Remove(id);
        }

        foreach (var (id, deseado) in deseados)
        {
            if (activos.ContainsKey(id)) continue;
            var vigilante = crearVigilante(deseado.Perfil);
            vigilante.Iniciar();
            activos[id] = (deseado.Firma, vigilante);
        }
    }

    public void Dispose()
    {
        temporizador?.Dispose();
        lock (candado)
        {
            foreach (var (_, vigilante) in activos.Values) vigilante.Dispose();
            activos.Clear();
        }
    }
}
