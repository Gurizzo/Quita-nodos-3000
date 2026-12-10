using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.Servicio;

/// <summary>Arranca el coordinador de perfiles mientras el servicio está en marcha.</summary>
public sealed class TrabajadorDePerfiles(ILogger<TrabajadorDePerfiles> registroHost) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancelacion)
    {
        Registro.LineaEscrita += linea => registroHost.LogInformation("{Linea}", linea);
        Registro.Info($"Servicio iniciado. Configuración: {RutasApp.ArchivoPerfiles}");

        using var coordinador = new CoordinadorDePerfiles(RutasApp.ArchivoPerfiles);
        coordinador.Iniciar();
        try
        {
            await Task.Delay(Timeout.Infinite, cancelacion);
        }
        catch (OperationCanceledException)
        {
        }
        Registro.Info("Servicio detenido.");
    }
}
