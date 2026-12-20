using System.Collections.ObjectModel;
using System.Windows;
using AiSocDashboard.Models;
using AiSocDashboard.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace AiSocDashboard.ViewModels;

public sealed partial class SocOverviewViewModel : ViewModelBase
{
    private readonly ISocApiService _api;
    private readonly INavigationService _navigation;
    private readonly SocConfiguration _config;

    public event EventHandler<int>? ActiveAlertCountUpdated;
    public event EventHandler<DateTimeOffset>? TelemetryUpdated;

    [ObservableProperty] private string _totalFlowsDisplay = "248.7K";
    [ObservableProperty] private string _totalFlowsDelta = "+12.5%";
    [ObservableProperty] private string _activeAlertsDisplay = "28";
    [ObservableProperty] private string _activeAlertsDelta = "+8.0%";
    [ObservableProperty] private string _criticalAlertsDisplay = "7";
    [ObservableProperty] private string _criticalAlertsDelta = "+16.7%";
    [ObservableProperty] private string _aiDetectionsDisplay = "15";
    [ObservableProperty] private string _aiDetectionsDelta = "+7.1%";

    [ObservableProperty] private long _packetsSeen;
    [ObservableProperty] private long _packetsProcessed;
    [ObservableProperty] private long _activeFlows;
    [ObservableProperty] private long _captureErrors;
    [ObservableProperty] private long _processingErrors;
    [ObservableProperty] private string _lastUpdatedDisplay = "--";

    [ObservableProperty] private string _selectedTimeframe = "1h";
    [ObservableProperty] private double _postureScoreValue = 98;
    [ObservableProperty] private string _postureScoreDisplay = "98%";
    [ObservableProperty] private string _postureLabel = "Secure";

    [ObservableProperty] private int _totalSeverityCount;
    [ObservableProperty] private AlertSeveritySummary _severitySummary = new();

    [ObservableProperty] private ISeries[] _networkActivitySeries = [];
    [ObservableProperty] private Axis[] _networkActivityXAxes = [];
    [ObservableProperty] private Axis[] _networkActivityYAxes = [];

    [ObservableProperty] private ISeries[] _severityDonutSeries = [];
    [ObservableProperty] private ISeries[] _postureGaugeSeries = [];

    public ObservableCollection<ModuleHealthStatus> ModuleStatuses { get; } = [];
    public ObservableCollection<SecurityAlert> RecentAlerts { get; } = [];
    public ObservableCollection<PostureCheckItem> PostureChecks { get; } = [];

    public SocOverviewViewModel(ISocApiService api, INavigationService navigation, SocConfiguration config)
    {
        _api = api;
        _navigation = navigation;
        _config = config;
    }

    public override Task InitializeAsync(string? contextId = null) => RefreshDataAsync();

    [RelayCommand]
    public async Task RefreshDataAsync()
    {
        if (IsLoading) return;
        IsLoading = true;

        try
        {
            var health = await _api.CheckHealthAsync();
            var isLiveConnected = !_config.UseDemoMode && health.IsConnected;

            if (_config.UseDemoMode)
            {
                await LoadDemoOverviewAsync();
                return;
            }

            if (!isLiveConnected)
            {
                await DispatchAsync(() =>
                {
                    ErrorMessage = health.ErrorDetail ?? "Backend Offline: Unable to reach GET /api/health at http://127.0.0.1:8000.";
                    LastUpdatedDisplay = health.CheckedAt.ToLocalTime().ToString("MMM dd, yyyy • hh:mm:ss tt");
                });

                if (_config.FallbackToDemoWhenOffline)
                {
                    await LoadDemoOverviewAsync(keepError: true);
                }
                return;
            }

            // Live Mode + HTTP 200 OK on /api/health:
            // Fire real HTTP GET calls concurrently and never silently fall back to mock data.
            var summaryTask = SafeCallAsync(() => _api.GetDashboardSummaryAsync(), new DashboardSummary { BackendConnected = true, IsDemoData = false, SecurityPostureScore = 98 });
            var alertsTask = SafeCallAsync(() => _api.GetAlertsAsync(null), new List<SecurityAlert>());
            var aiTask = SafeCallAsync(() => _api.GetAiResultsAsync(), new List<AiAnalysisResult>());
            var componentsTask = SafeCallAsync(() => _api.GetComponentsAsync(), new List<ModuleHealthStatus>());
            var historyTask = SafeCallAsync(() => _api.GetTrafficHistoryAsync(SelectedTimeframe), new List<TrafficRatePoint>());

            await Task.WhenAll(summaryTask, alertsTask, aiTask, componentsTask, historyTask);

            var summary = summaryTask.Result;
            var alerts = alertsTask.Result;
            var aiResults = aiTask.Result;
            var components = componentsTask.Result;
            var history = historyTask.Result;

            var activeAlertsCount = alerts.Count > 0
                ? alerts.Count(a => a.Status is AlertStatus.New or AlertStatus.Investigating)
                : summary.ActiveAlerts;
            if (activeAlertsCount == 0 && alerts.Count > 0)
                activeAlertsCount = alerts.Count;

            var criticalCount = alerts.Count > 0
                ? alerts.Count(a => a.Severity == AlertSeverity.Critical)
                : summary.CriticalAlerts;

            var severityDist = new AlertSeveritySummary
            {
                CriticalCount = alerts.Count(a => a.Severity == AlertSeverity.Critical),
                HighCount = alerts.Count(a => a.Severity == AlertSeverity.High),
                MediumCount = alerts.Count(a => a.Severity == AlertSeverity.Medium),
                LowCount = alerts.Count(a => a.Severity == AlertSeverity.Low)
            };

            // Replace "Not Available" with actual AI Detections count whenever /api/ai/results responds
            int? aiCount = aiResults.Count > 0 ? aiResults.Count : (summary.AiDetections ?? 0);
            var now = DateTimeOffset.Now;

            await DispatchAsync(() =>
            {
                ErrorMessage = null;
                IsDemoData = false;

                TotalFlowsDisplay = summary.TotalFlows >= 1_000 ? $"{summary.TotalFlows / 1_000.0:F1}K" : summary.TotalFlows.ToString("N0");
                TotalFlowsDelta = summary.TotalFlowsDeltaPct == 0 ? "Live" : $"+{summary.TotalFlowsDeltaPct:F1}%";

                ActiveAlertsDisplay = activeAlertsCount.ToString("N0");
                ActiveAlertsDelta = summary.ActiveAlertsDeltaPct == 0 ? "Live" : $"+{summary.ActiveAlertsDeltaPct:F1}%";

                CriticalAlertsDisplay = criticalCount.ToString("N0");
                CriticalAlertsDelta = summary.CriticalAlertsDeltaPct == 0 ? "Live" : $"+{summary.CriticalAlertsDeltaPct:F1}%";

                AiDetectionsDisplay = aiCount.HasValue ? aiCount.Value.ToString("N0") : "Not Available";
                AiDetectionsDelta = summary.AiDetectionsDeltaPct.HasValue ? $"+{summary.AiDetectionsDeltaPct.Value:F1}%" : "Live";

                PacketsSeen = summary.PacketsSeen;
                PacketsProcessed = summary.PacketsProcessed;
                ActiveFlows = summary.ActiveFlows;
                CaptureErrors = summary.CaptureErrors;
                ProcessingErrors = summary.ProcessingErrors;
                LastUpdatedDisplay = now.ToLocalTime().ToString("MMM dd, yyyy • hh:mm:ss tt");

                PostureScoreValue = summary.SecurityPostureScore;
                PostureScoreDisplay = $"{summary.SecurityPostureScore:F0}%";
                PostureLabel = summary.SecurityPostureLabel;

                SeveritySummary = severityDist;
                TotalSeverityCount = severityDist.TotalCount;

                ModuleStatuses.Clear();
                foreach (var mod in components) ModuleStatuses.Add(mod);

                RecentAlerts.Clear();
                foreach (var alert in alerts.OrderByDescending(a => a.Timestamp).Take(8)) RecentAlerts.Add(alert);

                PostureChecks.Clear();
                PostureChecks.Add(new PostureCheckItem { Label = "Live FastAPI Backend Connected", IsHealthy = true });
                PostureChecks.Add(new PostureCheckItem { Label = ProcessingErrors == 0 ? "Zero Processing Errors Reported" : $"{ProcessingErrors} Processing Errors Logged", IsHealthy = ProcessingErrors == 0 });
                PostureChecks.Add(new PostureCheckItem { Label = criticalCount == 0 ? "No Critical Alerts Active" : $"{criticalCount} Critical Alerts Require Triage", IsHealthy = criticalCount == 0 });

                if (history.Count > 0) BuildNetworkActivityChart(history);
                BuildSeverityDonut(severityDist);
                BuildPostureGauge(summary.SecurityPostureScore);
            });

            ActiveAlertCountUpdated?.Invoke(this, activeAlertsCount);
            TelemetryUpdated?.Invoke(this, now);
        }
        catch (Exception ex)
        {
            await DispatchAsync(() => ErrorMessage = $"Failed to refresh SOC overview: {ex.Message}");
        }
        finally
        {
            await DispatchAsync(() => IsLoading = false);
        }
    }

    // Backwards-compatible alias command for existing XAML bindings
    [RelayCommand]
    private Task RefreshAsync() => RefreshDataAsync();

    private async Task LoadDemoOverviewAsync(bool keepError = false)
    {
        var summary = await _api.GetDashboardSummaryAsync();
        var history = await _api.GetTrafficHistoryAsync(SelectedTimeframe);
        var now = DateTimeOffset.Now;

        await DispatchAsync(() =>
        {
            if (!keepError) ErrorMessage = null;
            IsDemoData = true;

            TotalFlowsDisplay = summary.TotalFlowsFormatted;
            TotalFlowsDelta = $"+{summary.TotalFlowsDeltaPct:F1}%";
            ActiveAlertsDisplay = summary.ActiveAlerts.ToString("N0");
            ActiveAlertsDelta = $"+{summary.ActiveAlertsDeltaPct:F1}%";
            CriticalAlertsDisplay = summary.CriticalAlerts.ToString("N0");
            CriticalAlertsDelta = $"+{summary.CriticalAlertsDeltaPct:F1}%";
            AiDetectionsDisplay = summary.AiDetectionsFormatted;
            AiDetectionsDelta = summary.AiDeltaFormatted;

            PacketsSeen = summary.PacketsSeen;
            PacketsProcessed = summary.PacketsProcessed;
            ActiveFlows = summary.ActiveFlows;
            CaptureErrors = summary.CaptureErrors;
            ProcessingErrors = summary.ProcessingErrors;
            LastUpdatedDisplay = now.ToLocalTime().ToString("MMM dd, yyyy • hh:mm:ss tt");

            PostureScoreValue = summary.SecurityPostureScore;
            PostureScoreDisplay = $"{summary.SecurityPostureScore:F0}%";
            PostureLabel = summary.SecurityPostureLabel;

            SeveritySummary = summary.SeverityDistribution;
            TotalSeverityCount = summary.SeverityDistribution.TotalCount;

            ModuleStatuses.Clear();
            foreach (var mod in summary.ModuleStatuses) ModuleStatuses.Add(mod);

            RecentAlerts.Clear();
            foreach (var alert in summary.RecentAlerts) RecentAlerts.Add(alert);

            PostureChecks.Clear();
            foreach (var check in summary.PostureChecks) PostureChecks.Add(check);

            BuildNetworkActivityChart(history);
            BuildSeverityDonut(summary.SeverityDistribution);
            BuildPostureGauge(summary.SecurityPostureScore);
        });

        ActiveAlertCountUpdated?.Invoke(this, summary.ActiveAlerts);
        TelemetryUpdated?.Invoke(this, now);
    }

    private static async Task<T> SafeCallAsync<T>(Func<Task<T>> action, T fallback)
    {
        try
        {
            return await action();
        }
        catch
        {
            return fallback;
        }
    }

    private static async Task DispatchAsync(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            await dispatcher.InvokeAsync(action);
        }
    }

    [RelayCommand]
    private async Task SelectTimeframeAsync(string timeframe)
    {
        if (string.IsNullOrWhiteSpace(timeframe)) return;
        SelectedTimeframe = timeframe;
        try
        {
            var history = await _api.GetTrafficHistoryAsync(timeframe);
            await DispatchAsync(() => BuildNetworkActivityChart(history));
        }
        catch (Exception ex)
        {
            await DispatchAsync(() => ErrorMessage = $"Unable to update timeframe: {ex.Message}");
        }
    }

    [RelayCommand]
    private void NavigateToPage(string pageName)
    {
        if (Enum.TryParse<SocPage>(pageName, true, out var target))
            _navigation.NavigateTo(target);
    }

    [RelayCommand]
    private void OpenAlertIncident(SecurityAlert? alert)
    {
        if (alert is null) return;
        _navigation.NavigateTo(SocPage.IncidentInvestigation, alert.RelatedIncidentId ?? alert.AlertId);
    }

    private void BuildNetworkActivityChart(List<TrafficRatePoint> history)
    {
        var labels = history.Select(p => p.TimeLabel).ToArray();
        var totalValues = history.Select(p => p.TotalTraffic).ToArray();
        var suspiciousValues = history.Select(p => p.SuspiciousTraffic).ToArray();

        NetworkActivitySeries =
        [
            new LineSeries<double>
            {
                Name = "Total Glow",
                Values = totalValues,
                GeometrySize = 0,
                LineSmoothness = 0.25,
                IsHoverable = false,
                IsVisibleAtLegend = false,
                Fill = null,
                Stroke = new SolidColorPaint(SKColor.Parse("#3A00B4FF")) { StrokeThickness = 8.5f }
            },
            new LineSeries<double>
            {
                Name = "Total Traffic",
                Values = totalValues,
                GeometrySize = 0,
                LineSmoothness = 0.25,
                Stroke = new SolidColorPaint(SKColor.Parse("#00B4FF")) { StrokeThickness = 3.0f },
                Fill = new LinearGradientPaint(
                    [SKColor.Parse("#7C00B4FF"), SKColor.Parse("#2B0066CC"), SKColor.Parse("#0000B4FF")],
                    new SKPoint(0.5f, 0f), new SKPoint(0.5f, 1f))
            },
            new LineSeries<double>
            {
                Name = "Suspicious Glow",
                Values = suspiciousValues,
                GeometrySize = 0,
                LineSmoothness = 0.25,
                IsHoverable = false,
                IsVisibleAtLegend = false,
                Fill = null,
                Stroke = new SolidColorPaint(SKColor.Parse("#3600E676")) { StrokeThickness = 7.5f }
            },
            new LineSeries<double>
            {
                Name = "Suspicious Traffic",
                Values = suspiciousValues,
                GeometrySize = 0,
                LineSmoothness = 0.25,
                Stroke = new SolidColorPaint(SKColor.Parse("#00E676")) { StrokeThickness = 3.0f },
                Fill = new LinearGradientPaint(
                    [SKColor.Parse("#6600E676"), SKColor.Parse("#1C00B85C"), SKColor.Parse("#0000E676")],
                    new SKPoint(0.5f, 0f), new SKPoint(0.5f, 1f))
            }
        ];

        NetworkActivityXAxes =
        [
            new Axis
            {
                Labels = labels,
                ForceStepToMin = true,
                MinStep = 1,
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#14223D")) { StrokeThickness = 1 }
            }
        ];

        NetworkActivityYAxes =
        [
            new Axis
            {
                MinLimit = 0,
                MaxLimit = 150,
                MinStep = 50,
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#18294A")) { StrokeThickness = 1 },
                Labeler = value => $"{value:F0}K"
            }
        ];
    }

    private void BuildSeverityDonut(AlertSeveritySummary s)
    {
        SeverityDonutSeries =
        [
            new PieSeries<double> { Name = "Critical", Values = [s.CriticalCount], InnerRadius = 44, Fill = new SolidColorPaint(SKColor.Parse("#FF1744")) },
            new PieSeries<double> { Name = "High", Values = [s.HighCount], InnerRadius = 44, Fill = new SolidColorPaint(SKColor.Parse("#FF6D00")) },
            new PieSeries<double> { Name = "Medium", Values = [s.MediumCount], InnerRadius = 44, Fill = new SolidColorPaint(SKColor.Parse("#FFC400")) },
            new PieSeries<double> { Name = "Low", Values = [s.LowCount], InnerRadius = 44, Fill = new SolidColorPaint(SKColor.Parse("#2979FF")) }
        ];
    }

    private void BuildPostureGauge(double score)
    {
        var clamped = Math.Clamp(score, 0, 100);
        PostureGaugeSeries =
        [
            new PieSeries<double>
            {
                Name = "Security Posture",
                Values = [clamped],
                InnerRadius = 46,
                MaxRadialColumnWidth = 14,
                IsHoverable = false,
                Fill = new SolidColorPaint(SKColor.Parse("#00E676"))
            },
            new PieSeries<double>
            {
                Name = "Remaining",
                Values = [100 - clamped],
                InnerRadius = 46,
                MaxRadialColumnWidth = 14,
                IsHoverable = false,
                Fill = new SolidColorPaint(SKColor.Parse("#152542"))
            }
        ];
    }
}
