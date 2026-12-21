using DurofixToolKit.Application.Abstractions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DurofixToolKit.Infrastructure.Sessions
{
    public sealed class ControllerRestoreHostedService : BackgroundService
    {
        private readonly IControllerCatalog _catalog;
        private readonly IToolSessionOperations _sessions;
        private readonly ILogger<ControllerRestoreHostedService> _logger;

        public ControllerRestoreHostedService(
            IControllerCatalog catalog,
            IToolSessionOperations sessions,
            ILogger<ControllerRestoreHostedService> logger)
        {
            _catalog = catalog;
            _sessions = sessions;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var endpoints = _catalog.Load();
            if (endpoints.Count == 0)
                return;

            await Task.WhenAll(endpoints.Select(async endpoint =>
            {
                try
                {
                    await _sessions.StartAsync(
                        endpoint,
                        subscribeToResults: true,
                        resetBusinessTimeout: true,
                        stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception, "Auto-connect {Endpoint} failed", endpoint);
                }
            })).ConfigureAwait(false);
        }
    }
}
