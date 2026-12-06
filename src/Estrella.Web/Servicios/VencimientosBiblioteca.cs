using Estrella.Application;
using Estrella.Application.Biblioteca;

namespace Estrella.Web.Servicios;

internal sealed class VencimientosBiblioteca(IServiceScopeFactory scopes, ILogger<VencimientosBiblioteca> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var intervalo = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var biblioteca = scope.ServiceProvider.GetRequiredService<ControlBiblioteca>();
                var resultado = await biblioteca.AplicarVencimientosAsync(stoppingToken);
                if (resultado.Error is { } error)
                    logger.LogWarning("Vencimientos de Biblioteca: {Detalle}", error);
                if (resultado.AvisoPendiente)
                    logger.LogWarning("Quedaron avisos de vencimiento pendientes de publicación.");
            }
            catch (DatosNoDisponiblesException error)
            {
                logger.LogDebug(error, "SQL Server no está disponible para revisar vencimientos de Biblioteca.");
            }
        }
        while (await intervalo.WaitForNextTickAsync(stoppingToken));
    }
}
