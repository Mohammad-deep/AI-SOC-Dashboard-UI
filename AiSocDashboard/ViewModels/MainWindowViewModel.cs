using System.Windows;
using System.Windows.Threading;
using AiSocDashboard.Models;
using AiSocDashboard.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiSocDashboard.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly INavigationService _navigation;
    private readonly SocConfiguration _config;
    private readonly ISocApiService _api;
    private readonly IRealtimeTelemetryService _telemetry;
    private readonly DispatcherTimer _clockTimer;
    private readonly DispatcherTimer _livePollTimer;
    private readonly HashSet<SocPage> _initializedPages = [];
    private bool _isLivePollRunning;

    public SocOverviewViewModel OverviewVm { get; }
    public NetworkMonitoringViewModel NetworkVm { get; }
    public AlertsDetectionViewModel AlertsVm { get; }
    public IncidentInvestigationViewModel IncidentVm { get; }
    public AiAnalysisViewModel AiVm { get; }
    public SiemReportsViewModel SiemVm { get; }

    [ObservableProperty] private ViewModelBase _currentViewModel;
    [ObservableProperty] private SocPage _currentPage = SocPage.Overview;
    [ObservableProperty] private string _globalSearchText = string.Empty;
    [ObservableProperty] private string _currentClockDisplay = DateTime.Now.ToString("MMM dd, yyyy • hh:mm:ss tt");
    [ObservableProperty] private string _lastUpdateDisplay = DateTime.Now.ToString("MMM dd, yyyy • hh:mm:ss tt");
    [ObservableProperty] private bool _isDemoMode;
    [ObservableProperty] private bool _isBackendOffline;
    [ObservableProperty] private string _monitoringBadgeText = "Demo Monitoring";
    [ObservableProperty] private string _systemStatusLabel = "Operational (Demo)";
    [ObservableProperty] private int _unreadAlertBadgeCount = 5;
    [ObservableProperty] private string _analystInitials;
    [ObservableProperty] private string _analystName;

    // Instant view-caching visibility flags (zero visual-tree teardown on sidebar clicks)
    public bool IsOverviewActive => CurrentPage == SocPage.Overview;
    public bool IsNetworkActive => CurrentPage == SocPage.NetworkMonitoring;
    public bool IsAlertsActive => CurrentPage == SocPage.AlertsDetection;
    public bool IsIncidentActive => CurrentPage == SocPage.IncidentInvestigation;
    public bool IsAiActive => CurrentPage == SocPage.AiAnalysis;
    public bool IsSiemActive => CurrentPage == SocPage.SiemReports;

    partial void OnCurrentPageChanged(SocPage value)
    {
        OnPropertyChanged(nameof(IsOverviewActive));
        OnPropertyChanged(nameof(IsNetworkActive));
        OnPropertyChanged(nameof(IsAlertsActive));
        OnPropertyChanged(nameof(IsIncidentActive));
        OnPropertyChanged(nameof(IsAiActive));
        OnPropertyChanged(nameof(IsSiemActive));
    }

    public MainWindowViewModel(
        INavigationService navigation,
        SocConfiguration config,
        ISocApiService api,
        IRealtimeTelemetryService telemetry,
        SocOverviewViewModel overviewVm,
        NetworkMonitoringViewModel networkVm,
        AlertsDetectionViewModel alertsVm,
        IncidentInvestigationViewModel incidentVm,
        AiAnalysisViewModel aiVm,
        SiemReportsViewModel siemVm)
    {
        _navigation = navigation;
        _config = config;
        _api = api;
        _telemetry = telemetry;

        OverviewVm = overviewVm;
        NetworkVm = networkVm;
        AlertsVm = alertsVm;
        IncidentVm = incidentVm;
        AiVm = aiVm;
        SiemVm = siemVm;

        _currentViewModel = OverviewVm;
        _isDemoMode = _config.UseDemoMode;
        _analystInitials = _config.AnalystInitials;
        _analystName = _config.AnalystName;

        _navigation.NavigationRequested += OnNavigationRequested;
        _api.BackendHealthChanged += OnBackendHealthChanged;
        _telemetry.TrafficTickReceived += OnTelemetryTick;

        OverviewVm.ActiveAlertCountUpdated += OnActiveAlertCountUpdated;
        OverviewVm.TelemetryUpdated += OnTelemetryTimestampUpdated;
        AlertsVm.ActiveAlertCountUpdated += OnActiveAlertCountUpdated;

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => CurrentClockDisplay = DateTime.Now.ToString("MMM dd, yyyy • hh:mm:ss tt");
        _clockTimer.Start();

        _livePollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(Math.Clamp(_config.PollingIntervalSeconds, 3, 60))
        };
        _livePollTimer.Tick += async (_, _) => await PollLiveBackendTickAsync();
    }

    public async Task InitializeAsync()
    {
        try
        {
            if (_config.UseDemoMode)
            {
                await _telemetry.StartAsync();
            }
            else
            {
                _livePollTimer.Start();
            }

            await RefreshDataAsync();
        }
        catch
        {
            // Startup errors are surfaced inside view banners; never crash window launch
        }
    }

    [RelayCommand]
    private void Navigate(string pageName)
    {
        if (Enum.TryParse<SocPage>(pageName, true, out var target))
            _navigation.NavigateTo(target);
    }

    [RelayCommand]
    private void ExecuteGlobalSearch()
    {
        if (string.IsNullOrWhiteSpace(GlobalSearchText)) return;
        _navigation.NavigateTo(SocPage.AlertsDetection, GlobalSearchText.Trim());
    }

    [RelayCommand]
    public async Task RefreshDataAsync()
    {
        try
        {
            // Always run fresh Overview + active page refresh (fires GET /api/health, summary, alerts, ai/results, components)
            await OverviewVm.RefreshDataAsync();
            _initializedPages.Add(SocPage.Overview);

            if (CurrentPage != SocPage.Overview)
            {
                await CurrentViewModel.InitializeAsync();
                _initializedPages.Add(CurrentPage);
            }
            else if (!_config.UseDemoMode && _api.IsBackendHealthy)
            {
                // Keep Alerts & AI Analysis pages synchronized with the latest live backend payload
                if (_initializedPages.Contains(SocPage.AlertsDetection))
                    await AlertsVm.InitializeAsync();
                if (_initializedPages.Contains(SocPage.AiAnalysis))
                    await AiVm.InitializeAsync();
            }

            await DispatchAsync(() =>
                LastUpdateDisplay = DateTime.Now.ToString("MMM dd, yyyy • hh:mm:ss tt"));
        }
        catch
        {
            // Individual ViewModels capture and display their own error banner safely
        }
    }

    [RelayCommand]
    private async Task ToggleDemoModeAsync()
    {
        try
        {
            var nextDemo = !IsDemoMode;
            IsDemoMode = nextDemo;
            _config.SetDemoMode(nextDemo);

            if (nextDemo)
            {
                _livePollTimer.Stop();
                IsBackendOffline = false;
                MonitoringBadgeText = "Demo Monitoring";
                SystemStatusLabel = "Operational (Demo)";
                await _telemetry.StartAsync();
            }
            else
            {
                await _telemetry.StopAsync();
                IsBackendOffline = false;
                MonitoringBadgeText = "Connecting...";
                SystemStatusLabel = "Connecting...";
                _livePollTimer.Start();
            }

            _initializedPages.Clear();
            await RefreshDataAsync();
        }
        catch
        {
            // Keep UI responsive even if toggle hits a transient network error
        }
    }

    private async Task PollLiveBackendTickAsync()
    {
        if (_config.UseDemoMode || _isLivePollRunning) return;
        _isLivePollRunning = true;
        try
        {
            await RefreshDataAsync();
        }
        finally
        {
            _isLivePollRunning = false;
        }
    }

    private async void OnNavigationRequested(object? sender, NavigationRequestEventArgs e)
    {
        try
        {
            CurrentPage = e.TargetPage;
            CurrentViewModel = e.TargetPage switch
            {
                SocPage.Overview => OverviewVm,
                SocPage.NetworkMonitoring => NetworkVm,
                SocPage.AlertsDetection => AlertsVm,
                SocPage.IncidentInvestigation => IncidentVm,
                SocPage.AiAnalysis => AiVm,
                SocPage.SiemReports => SiemVm,
                _ => OverviewVm
            };

            // Always refresh in Live Mode on visit, or on first visit / contextual nav in Demo Mode
            bool needsInit = !_config.UseDemoMode || !_initializedPages.Contains(e.TargetPage) || !string.IsNullOrWhiteSpace(e.ContextId);
            if (needsInit)
            {
                await CurrentViewModel.InitializeAsync(e.ContextId);
                _initializedPages.Add(e.TargetPage);
                LastUpdateDisplay = DateTime.Now.ToString("MMM dd, yyyy • hh:mm:ss tt");
            }
        }
        catch
        {
            // Never allow unhandled async void exceptions to close WPF app
        }
    }

    private async void OnBackendHealthChanged(object? sender, BackendHealthStatus status)
    {
        try
        {
            await DispatchAsync(() =>
            {
                if (status.IsDemoMode)
                {
                    IsBackendOffline = false;
                    MonitoringBadgeText = "Demo Monitoring";
                    SystemStatusLabel = "Operational (Demo)";
                }
                else if (status.IsConnected)
                {
                    IsBackendOffline = false;
                    MonitoringBadgeText = "Connected";
                    SystemStatusLabel = "Connected";
                    LastUpdateDisplay = status.CheckedAt.ToLocalTime().ToString("MMM dd, yyyy • hh:mm:ss tt");
                }
                else
                {
                    IsBackendOffline = true;
                    MonitoringBadgeText = "Backend Offline";
                    SystemStatusLabel = "Backend Offline";
                }
            });
        }
        catch
        {
            // Ignore dispatcher shutdown races
        }
    }

    private async void OnActiveAlertCountUpdated(object? sender, int count)
    {
        try
        {
            await DispatchAsync(() => UnreadAlertBadgeCount = Math.Max(0, count));
        }
        catch
        {
            // Ignore dispatcher shutdown races
        }
    }

    private async void OnTelemetryTimestampUpdated(object? sender, DateTimeOffset ts)
    {
        try
        {
            await DispatchAsync(() => LastUpdateDisplay = ts.ToLocalTime().ToString("MMM dd, yyyy • hh:mm:ss tt"));
        }
        catch
        {
            // Ignore dispatcher shutdown races
        }
    }

    private async void OnTelemetryTick(object? sender, TrafficRatePoint e)
    {
        if (!_config.UseDemoMode) return;
        try
        {
            await DispatchAsync(() => LastUpdateDisplay = DateTime.Now.ToString("MMM dd, yyyy • hh:mm:ss tt"));
        }
        catch
        {
            // Ignore dispatcher shutdown races
        }
    }

    private static async Task DispatchAsync(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
            action();
        else
            await dispatcher.InvokeAsync(action);
    }
}
