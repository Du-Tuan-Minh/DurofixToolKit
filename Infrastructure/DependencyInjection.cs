using DurofixToolKit.Application.Abstractions;
using DurofixToolKit.Infrastructure.Abstractions;
using DurofixToolKit.Infrastructure.Configuration;
using DurofixToolKit.Infrastructure.Diagnostics;
using DurofixToolKit.Infrastructure.Sessions;
using DurofixToolKit.Infrastructure.Strategies.Abstractions;
using DurofixToolKit.Infrastructure.Strategies.Implementations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DurofixToolKit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var settingsPath = configuration["Settings:Path"];
        if (string.IsNullOrWhiteSpace(settingsPath))
        {
            settingsPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DurofixToolKit",
                "settings.json");
        }

        services.AddSingleton<ISettingsService>(_ => new JsonSettingsService(settingsPath));
        var settingsDirectory = Path.GetDirectoryName(settingsPath);
        if (string.IsNullOrEmpty(settingsDirectory))
            settingsDirectory = AppContext.BaseDirectory;

        services.AddSingleton<IControllerCatalog>(serviceProvider =>
            new JsonControllerCatalog(
                Path.Combine(settingsDirectory, "controllers.json"),
                serviceProvider.GetRequiredService<ILogger<JsonControllerCatalog>>()));
        services.AddSingleton<IDiagnosticLogService, FileDiagnosticLogService>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IToolSessionFactory>(serviceProvider =>
            new ToolSessionFactory(
                serviceProvider.GetRequiredService<ISettingsService>(),
                serviceProvider.GetRequiredService<TimeProvider>(),
                serviceProvider.GetRequiredService<IDiagnosticLogService>()));
        services.AddSingleton<IToolSessionManager, ToolSessionManager>();
        services.AddSingleton<IProgramSelectionStrategyFactory, ProgramSelectionStrategyFactory>();
        services.AddSingleton<IToolSessionOperations, ToolSessionOperations>();
        services.AddHostedService<ControllerRestoreHostedService>();

        return services;
    }
}
