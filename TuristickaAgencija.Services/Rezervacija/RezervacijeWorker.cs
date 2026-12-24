using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace TuristickaAgencija.Services.Rezervacija
{
    public class RezervacijeWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RezervacijeWorker> _logger;

        public RezervacijeWorker(IServiceScopeFactory scopeFactory, ILogger<RezervacijeWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);
            try
            {
                do
                {
                    await ObradiAsync(stoppingToken);
                }
                while (await timer.WaitForNextTickAsync(stoppingToken));
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task ObradiAsync(CancellationToken token)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var tok = scope.ServiceProvider.GetRequiredService<IRezervacijaTok>();
                var otkazano = await tok.OtkaziNeplaceneAsync(token);
                var zavrseno = await tok.ZavrsiIstekleAsync(token);
                await tok.IzvrsiPovrateAsync(token);
                if (otkazano + zavrseno > 0)
                {
                    _logger.LogInformation("Automatska obrada rezervacija: otkazano {Otkazano}, završeno {Zavrseno}.", otkazano, zavrseno);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Automatska obrada rezervacija nije uspjela.");
            }
        }
    }
}
