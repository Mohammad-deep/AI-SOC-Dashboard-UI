using System.Windows;
using System.Windows.Threading;
using AiSocDashboard.Services;
using AiSocDashboard.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AiSocDashboard;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        var mainViewModel = _serviceProvider.GetRequiredService<MainWindowViewModel>();
        mainWindow.DataContext = mainViewModel;
        mainWindow.Show();

        try
        {
            await mainViewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            var logger = _serviceProvider.GetService<ILogger<App>>();
            logger?.LogError(ex, "Startup initialization error.");
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider is not null)
        {
            var telemetry = _serviceProvider.GetService<IRealtimeTelemetryService>();
            if (telemetry is not null)
                await telemetry.DisposeAsync();

            await _serviceProvider.DisposeAsync();
        }

        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder =>
        {
            builder.AddDebug();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        services.AddHttpClient("SocBackend");

        services.AddSingleton(_ => SocConfiguration.LoadFromAppSettings());
        services.AddSingleton<MockSocDataService>();
        services.AddSingleton<ISocApiService, SocApiService>();
        services.AddSingleton<IRealtimeTelemetryService, SignalRTelemetryService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<IReportExportService, ReportExportService>();

        services.AddSingleton<SocOverviewViewModel>();
        services.AddSingleton<NetworkMonitoringViewModel>();
        services.AddSingleton<AlertsDetectionViewModel>();
        services.AddSingleton<IncidentInvestigationViewModel>();
        services.AddSingleton<AiAnalysisViewModel>();
        services.AddSingleton<SiemReportsViewModel>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var logger = _serviceProvider?.GetService<ILogger<App>>();
        logger?.LogError(e.Exception, "Unhandled UI dispatcher exception.");
        MessageBox.Show(
            $"An unexpected error occurred in the SOC dashboard:\n{e.Exception.Message}",
            "AI-Powered SOC Dashboard",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }
}
