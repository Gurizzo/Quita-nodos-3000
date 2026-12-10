using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.App;

public enum EstadoServicio { NoInstalado, Detenido, Iniciando, EnMarcha, Deteniendo, Desconocido }

/// <summary>
/// Instala, controla y desinstala el servicio de Windows. La app corre sin permisos de administrador:
/// cada acción se hace abriendo esta misma app con UAC y el argumento "--servicio &lt;accion&gt;".
/// </summary>
public static class ServicioWindows
{
    public const string Instalar = "instalar";
    public const string Desinstalar = "desinstalar";
    public const string Iniciar = "iniciar";
    public const string Detener = "detener";

    public static string RutaExeServicio =>
        Path.Combine(AppContext.BaseDirectory, RutasApp.SubcarpetaServicio, RutasApp.ExeServicio);

    public static EstadoServicio Estado()
    {
        try
        {
            using var servicio = Buscar();
            if (servicio is null) return EstadoServicio.NoInstalado;
            return servicio.Status switch
            {
                ServiceControllerStatus.Running => EstadoServicio.EnMarcha,
                ServiceControllerStatus.Stopped => EstadoServicio.Detenido,
                ServiceControllerStatus.StartPending or ServiceControllerStatus.ContinuePending => EstadoServicio.Iniciando,
                ServiceControllerStatus.StopPending or ServiceControllerStatus.PausePending => EstadoServicio.Deteniendo,
                _ => EstadoServicio.Desconocido,
            };
        }
        catch
        {
            return EstadoServicio.Desconocido;
        }
    }

    /// <summary>
    /// Abre esta app con UAC para hacer la acción. Devuelve null si salió bien, o el mensaje de error.
    /// </summary>
    public static async Task<string?> EjecutarElevadoAsync(string accion)
    {
        var resultado = Path.Combine(Path.GetTempPath(), $"quitanodos-{Guid.NewGuid():N}.txt");
        try
        {
            var inicio = new ProcessStartInfo(Environment.ProcessPath!)
            {
                UseShellExecute = true,
                Verb = "runas",
                Arguments = $"--servicio {accion} --resultado \"{resultado}\"",
            };
            using var proceso = Process.Start(inicio)!;
            await proceso.WaitForExitAsync();
            if (proceso.ExitCode == 0) return null;
            return File.Exists(resultado) ? File.ReadAllText(resultado) : $"La acción terminó con el código {proceso.ExitCode}.";
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return "Se canceló el aviso de permisos de Windows (UAC).";
        }
        finally
        {
            try { File.Delete(resultado); } catch { }
        }
    }

    /// <summary>Lo que hace la app cuando se abre con UAC. Devuelve el código de salida.</summary>
    public static int EjecutarAccion(string accion, string? rutaResultado)
    {
        try
        {
            switch (accion)
            {
                case Instalar: HacerInstalar(); break;
                case Desinstalar: HacerDesinstalar(); break;
                case Iniciar: HacerIniciar(); break;
                case Detener: HacerDetener(); break;
                default: throw new ArgumentException($"Acción desconocida: {accion}");
            }
            return 0;
        }
        catch (Exception ex)
        {
            Registro.Error($"Servicio ({accion}): {ex.Message}");
            if (rutaResultado is not null)
            {
                try { File.WriteAllText(rutaResultado, ex.Message); } catch { }
            }
            return 1;
        }
    }

    private static void HacerInstalar()
    {
        if (Buscar() is not null) throw new InvalidOperationException("El servicio ya está instalado.");
        if (!File.Exists(RutaExeServicio))
            throw new FileNotFoundException($"No se encontró {RutasApp.ExeServicio} en la carpeta \"{RutasApp.SubcarpetaServicio}\" junto a la app.");

        PrepararCarpetaDeDatos();
        EjecutarSc("create", RutasApp.NombreServicio, "binPath=", $"\"{RutaExeServicio}\"", "start=", "auto",
            "DisplayName=", RutasApp.NombreVisibleServicio);
        EjecutarSc("description", RutasApp.NombreServicio, RutasApp.DescripcionServicio);
        // Si falla, Windows lo vuelve a arrancar.
        EjecutarSc("failure", RutasApp.NombreServicio, "reset=", "86400", "actions=", "restart/60000/restart/60000/restart/300000");
        Registro.Info("Servicio instalado.");
        HacerIniciar();
    }

    private static void HacerDesinstalar()
    {
        HacerDetener();
        EjecutarSc("delete", RutasApp.NombreServicio);
        Registro.Info("Servicio desinstalado.");
    }

    private static void HacerIniciar()
    {
        using var servicio = Buscar() ?? throw new InvalidOperationException("El servicio no está instalado.");
        if (servicio.Status == ServiceControllerStatus.Running) return;
        servicio.Start();
        servicio.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
    }

    private static void HacerDetener()
    {
        using var servicio = Buscar();
        if (servicio is null || servicio.Status == ServiceControllerStatus.Stopped) return;
        servicio.Stop();
        servicio.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
    }

    /// <summary>
    /// Crea la carpeta de datos y da permiso de modificación a los usuarios autenticados: el servicio
    /// (LocalSystem) y la app (usuario común) tienen que poder escribir la configuración y el registro.
    /// </summary>
    private static void PrepararCarpetaDeDatos()
    {
        var carpeta = Directory.CreateDirectory(RutasApp.CarpetaDatos);
        var seguridad = carpeta.GetAccessControl();
        var usuarios = new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null);
        seguridad.AddAccessRule(new FileSystemAccessRule(usuarios, FileSystemRights.Modify,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        carpeta.SetAccessControl(seguridad);
    }

    private static ServiceController? Buscar() =>
        ServiceController.GetServices().FirstOrDefault(s =>
            string.Equals(s.ServiceName, RutasApp.NombreServicio, StringComparison.OrdinalIgnoreCase));

    private static void EjecutarSc(params string[] argumentos)
    {
        var inicio = new ProcessStartInfo("sc.exe")
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argumento in argumentos) inicio.ArgumentList.Add(argumento);
        using var proceso = Process.Start(inicio)!;
        var salida = proceso.StandardOutput.ReadToEnd() + proceso.StandardError.ReadToEnd();
        proceso.WaitForExit();
        if (proceso.ExitCode != 0)
            throw new InvalidOperationException($"sc.exe {argumentos[0]} falló ({proceso.ExitCode}): {salida.Trim()}");
    }
}
