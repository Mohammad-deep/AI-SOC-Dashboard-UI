using System.Collections.ObjectModel;
using AiSocDashboard.Models;
using AiSocDashboard.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace AiSocDashboard.ViewModels;

public sealed partial class SiemReportsViewModel : ViewModelBase
{
    private readonly ISocApiService _api;
    private readonly INavigationService _navigation;
    private readonly IReportExportService _export;

    [ObservableProperty] private ModuleOperationalStatus _siemModuleStatus = ModuleOperationalStatus.Planned;
    [ObservableProperty] private string _integrationBannerText = "SIEM module is PLANNED. Showing Demo / Mock schema preview.";
    [ObservableProperty] private string _eventSearchText = string.Empty;
    [ObservableProperty] private string _selectedEventSource = "All Sources";
    [ObservableProperty] private string _selectedEventSeverity = "All Severities";
    [ObservableProperty] private string _selectedRange = "24h";

    [ObservableProperty] private ReportType _selectedReportType = ReportType.DailySecurityReport;
    [ObservableProperty] private ExportFormat _selectedExportFormat = ExportFormat.Pdf;

    [ObservableProperty] private AlertSeveritySummary _severitySummary = new();

    [ObservableProperty] private ISeries[] _alertsOverTimeSeries = [];
    [ObservableProperty] private Axis[] _alertsOverTimeXAxes = [];
    [ObservableProperty] private Axis[] _alertsOverTimeYAxes = [];

    [ObservableProperty] private ISeries[] _severityDonutSeries = [];

    [ObservableProperty] private ISeries[] _detectionTypesBarSeries = [];
    [ObservableProperty] private Axis[] _detectionTypesXAxes = [];
    [ObservableProperty] private Axis[] _detectionTypesYAxes = [];

    public ObservableCollection<SiemEventRecord> Events { get; } = [];
    public ObservableCollection<SiemCorrelationGroup> Correlations { get; } = [];
    public ObservableCollection<GeneratedReportRecord> Reports { get; } = [];

    public ObservableCollection<string> EventSourceOptions { get; } =
        ["All Sources", "Network Monitoring", "Existing Rules Engine", "AI Detection"];

    public ObservableCollection<string> EventSeverityOptions { get; } =
        ["All Severities", "Critical", "High", "Medium", "Low"];

    public ObservableCollection<ReportType> ReportTypes { get; } =
    [
        ReportType.DailySecurityReport,
        ReportType.WeeklySummary,
        ReportType.DetectionStatistics,
        ReportType.IncidentReport
    ];

    public ObservableCollection<ExportFormat> ExportFormats { get; } =
        [ExportFormat.Pdf, ExportFormat.Csv];

    public SiemReportsViewModel(ISocApiService api, INavigationService navigation, IReportExportService export)
    {
        _api = api;
        _navigation = navigation;
        _export = export;
    }

    public override async Task InitializeAsync(string? contextId = null)
    {
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (IsLoading) return;
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var stats = await _api.GetSiemStatisticsAsync();
            var correlations = await _api.GetSiemCorrelationsAsync();
            var reports = await _api.GetReportsAsync();

            IsDemoData = _api.IsUsingDemoData || stats.IsDemoData;
            SiemModuleStatus = stats.SiemModuleStatus;
            IntegrationBannerText = stats.IntegrationStatusMessage;
            SeveritySummary = stats.SeverityDistribution;

            Correlations.Clear();
            foreach (var c in correlations) Correlations.Add(c);

            Reports.Clear();
            foreach (var r in reports) Reports.Add(r);

            BuildAnalyticsCharts(stats);
            await SearchEventsAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load SIEM & Reports: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task SearchEventsAsync()
    {
        try
        {
            DetectionSourceCategory? src = SelectedEventSource switch
            {
                "Network Monitoring" => DetectionSourceCategory.LiveCapture,
                "Existing Rules Engine" => DetectionSourceCategory.ExistingRulesEngine,
                "AI Detection" => DetectionSourceCategory.AiDetection,
                _ => null
            };
            AlertSeverity? sev = Enum.TryParse<AlertSeverity>(SelectedEventSeverity, out var parsed) ? parsed : null;

            var list = await _api.GetSiemEventsAsync(EventSearchText, src, sev);
            Events.Clear();
            foreach (var ev in list) Events.Add(ev);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Event search failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private void SelectRange(string range) => SelectedRange = range;

    [RelayCommand]
    private void OpenRelatedIncident(string? incidentId)
    {
        if (string.IsNullOrWhiteSpace(incidentId) || incidentId == "None") return;
        _navigation.NavigateTo(SocPage.IncidentInvestigation, incidentId);
    }

    [RelayCommand]
    private async Task GenerateAndExportReportAsync()
    {
        try
        {
            var report = await _api.GenerateReportAsync(new ReportGenerationRequest
            {
                ReportType = SelectedReportType,
                Format = SelectedExportFormat,
                DateRange = SelectedRange
            });

            Reports.Insert(0, report);
            var incidents = await _api.GetIncidentsAsync();
            var saved = _export.ExportReport(report, Events, incidents);
            StatusBannerMessage = !string.IsNullOrWhiteSpace(saved)
                ? $"Generated and exported '{report.Title}' to {saved}"
                : $"Report '{report.Title}' generated in catalog (export cancelled).";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Report generation failed: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ExportExistingReportAsync(GeneratedReportRecord? report)
    {
        if (report is null) return;
        try
        {
            var incidents = await _api.GetIncidentsAsync();
            var saved = _export.ExportReport(report, Events, incidents);
            if (!string.IsNullOrWhiteSpace(saved))
                StatusBannerMessage = $"Exported '{report.Title}' to {saved}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Export failed: {ex.Message}";
        }
    }

    private void BuildAnalyticsCharts(SiemAnalyticsSnapshot stats)
    {
        AlertsOverTimeSeries =
        [
            new LineSeries<double>
            {
                Name = "Alerts",
                Values = stats.AlertsOverTime.Select(p => (double)p.AlertCount).ToArray(),
                GeometrySize = 0,
                LineSmoothness = 0.65,
                Stroke = new SolidColorPaint(SKColor.Parse("#00A3FF")) { StrokeThickness = 2.6f },
                Fill = new LinearGradientPaint(
                    [SKColor.Parse("#4500A3FF"), SKColor.Parse("#0000A3FF")],
                    new SKPoint(0.5f, 0f), new SKPoint(0.5f, 1f))
            }
        ];

        AlertsOverTimeXAxes =
        [
            new Axis
            {
                Labels = stats.AlertsOverTime.Select(p => p.TimeLabel).ToArray(),
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#192744"))
            }
        ];

        AlertsOverTimeYAxes =
        [
            new Axis
            {
                MinLimit = 0,
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#192744"))
            }
        ];

        var s = stats.SeverityDistribution;
        SeverityDonutSeries =
        [
            new PieSeries<double> { Name = "Critical", Values = [s.CriticalCount], InnerRadius = 46, Fill = new SolidColorPaint(SKColor.Parse("#FF1744")) },
            new PieSeries<double> { Name = "High", Values = [s.HighCount], InnerRadius = 46, Fill = new SolidColorPaint(SKColor.Parse("#FF6D00")) },
            new PieSeries<double> { Name = "Medium", Values = [s.MediumCount], InnerRadius = 46, Fill = new SolidColorPaint(SKColor.Parse("#FFC400")) },
            new PieSeries<double> { Name = "Low", Values = [s.LowCount], InnerRadius = 46, Fill = new SolidColorPaint(SKColor.Parse("#2979FF")) }
        ];

        DetectionTypesBarSeries =
        [
            new ColumnSeries<double>
            {
                Name = "Detections",
                Values = stats.DetectionTypes.Select(d => (double)d.Count).ToArray(),
                MaxBarWidth = 34,
                Rx = 5,
                Ry = 5,
                Fill = new LinearGradientPaint(
                    [SKColor.Parse("#9D4EDD"), SKColor.Parse("#00A3FF")],
                    new SKPoint(0.5f, 0f), new SKPoint(0.5f, 1f))
            }
        ];

        DetectionTypesXAxes =
        [
            new Axis
            {
                Labels = stats.DetectionTypes.Select(d => d.Category).ToArray(),
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#192744"))
            }
        ];

        DetectionTypesYAxes =
        [
            new Axis
            {
                MinLimit = 0,
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#192744"))
            }
        ];
    }
}
