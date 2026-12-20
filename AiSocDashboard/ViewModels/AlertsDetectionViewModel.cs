using System.Collections.ObjectModel;
using System.Windows;
using AiSocDashboard.Models;
using AiSocDashboard.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiSocDashboard.ViewModels;

public sealed partial class AlertsDetectionViewModel : ViewModelBase
{
    private readonly ISocApiService _api;
    private readonly INavigationService _navigation;
    private readonly IReportExportService _export;

    public event EventHandler<int>? ActiveAlertCountUpdated;

    private List<SecurityAlert> _allAlerts = [];
    private bool _suppressAutoFilter;

    [ObservableProperty] private AlertSeveritySummary _summary = new();
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedSourceOption = "All Sources";
    [ObservableProperty] private string _selectedSeverityOption = "All Severities";
    [ObservableProperty] private string _selectedStatusOption = "All Statuses";
    [ObservableProperty] private string _selectedTimeRange = "Last 24h";
    [ObservableProperty] private bool _hasNoMatchingAlerts;

    [ObservableProperty] private SecurityAlert? _selectedAlert;
    [ObservableProperty] private AlertStatus _editableAlertStatus = AlertStatus.New;

    public ObservableCollection<SecurityAlert> FilteredAlerts { get; } = [];
    public ObservableCollection<SecurityAlert> Alerts => FilteredAlerts;

    public ObservableCollection<string> SourceOptions { get; } =
    [
        "All Sources",
        "Existing Rules Engine",
        "Anomaly Rules Engine",
        "AI Detection",
        "SIEM Correlation"
    ];

    public ObservableCollection<string> SeverityOptions { get; } =
        ["All Severities", "Critical", "High", "Medium", "Low"];

    public ObservableCollection<string> StatusOptions { get; } =
        ["All Statuses", "New", "Investigating", "Resolved", "False Positive"];

    public ObservableCollection<string> TimeRangeOptions { get; } =
        ["Last 1h", "Last 6h", "Last 24h", "Last 7d"];

    public ObservableCollection<AlertStatus> AvailableStatuses { get; } =
        [AlertStatus.New, AlertStatus.Investigating, AlertStatus.Resolved, AlertStatus.FalsePositive];

    public AlertsDetectionViewModel(ISocApiService api, INavigationService navigation, IReportExportService export)
    {
        _api = api;
        _navigation = navigation;
        _export = export;
    }

    partial void OnSelectedAlertChanged(SecurityAlert? value)
    {
        if (value is not null)
            EditableAlertStatus = value.Status;
    }

    partial void OnSearchTextChanged(string value)
    {
        if (!_suppressAutoFilter) ApplyLocalFilters();
    }

    partial void OnSelectedSourceOptionChanged(string value)
    {
        if (!_suppressAutoFilter) ApplyLocalFilters();
    }

    partial void OnSelectedSeverityOptionChanged(string value)
    {
        if (!_suppressAutoFilter) ApplyLocalFilters();
    }

    partial void OnSelectedStatusOptionChanged(string value)
    {
        if (!_suppressAutoFilter) ApplyLocalFilters();
    }

    partial void OnSelectedTimeRangeChanged(string value)
    {
        if (!_suppressAutoFilter) ApplyLocalFilters();
    }

    public override async Task InitializeAsync(string? contextId = null)
    {
        if (!string.IsNullOrWhiteSpace(contextId))
        {
            _suppressAutoFilter = true;
            SearchText = contextId;
            _suppressAutoFilter = false;
        }

        await ApplyFiltersAsync();
    }

    [RelayCommand]
    private async Task ApplyFiltersAsync()
    {
        if (IsLoading) return;
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var fetched = await _api.GetAlertsAsync(null);
            var summary = new AlertSeveritySummary
            {
                CriticalCount = fetched.Count(a => a.Severity == AlertSeverity.Critical),
                HighCount = fetched.Count(a => a.Severity == AlertSeverity.High),
                MediumCount = fetched.Count(a => a.Severity == AlertSeverity.Medium),
                LowCount = fetched.Count(a => a.Severity == AlertSeverity.Low)
            };

            var dispatcher = Application.Current?.Dispatcher;
            void UpdateUi()
            {
                Summary = summary;
                IsDemoData = _api.IsUsingDemoData || fetched.Any(r => r.IsDemoData);
                _allAlerts = fetched;
                ApplyLocalFilters();
            }

            if (dispatcher is null || dispatcher.CheckAccess()) UpdateUi();
            else await dispatcher.InvokeAsync(UpdateUi);

            var activeCount = fetched.Count(a => a.Status is AlertStatus.New or AlertStatus.Investigating);
            if (activeCount == 0 && fetched.Count > 0) activeCount = fetched.Count;
            ActiveAlertCountUpdated?.Invoke(this, activeCount);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load alerts: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ApplyLocalFilters()
    {
        IEnumerable<SecurityAlert> query = _allAlerts;

        // 1. Source Component filter
        if (!string.IsNullOrWhiteSpace(SelectedSourceOption) &&
            !SelectedSourceOption.Equals("All Sources", StringComparison.OrdinalIgnoreCase))
        {
            DetectionSourceCategory? expectedSource = SelectedSourceOption.Trim() switch
            {
                var s when s.Equals("Existing Rules Engine", StringComparison.OrdinalIgnoreCase) => DetectionSourceCategory.ExistingRulesEngine,
                var s when s.Equals("Anomaly Rules Engine", StringComparison.OrdinalIgnoreCase) => DetectionSourceCategory.AnomalyRulesEngine,
                var s when s.Equals("AI Detection", StringComparison.OrdinalIgnoreCase) => DetectionSourceCategory.AiDetection,
                var s when s.Equals("SIEM Correlation", StringComparison.OrdinalIgnoreCase) => DetectionSourceCategory.SiemCorrelation,
                _ => null
            };

            if (expectedSource.HasValue)
            {
                query = query.Where(a => a.SourceCategory == expectedSource.Value);
            }
            else
            {
                query = query.Where(a => a.SourceComponentDisplay.Equals(SelectedSourceOption, StringComparison.OrdinalIgnoreCase));
            }
        }

        // 2. Severity filter (strict exact match)
        if (!string.IsNullOrWhiteSpace(SelectedSeverityOption) &&
            !SelectedSeverityOption.Equals("All Severities", StringComparison.OrdinalIgnoreCase) &&
            Enum.TryParse<AlertSeverity>(SelectedSeverityOption.Trim(), ignoreCase: true, out var severity))
        {
            query = query.Where(a => a.Severity == severity);
        }

        // 3. Status filter (handles both "False Positive" and "FalsePositive")
        if (!string.IsNullOrWhiteSpace(SelectedStatusOption) &&
            !SelectedStatusOption.Equals("All Statuses", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedStatus = SelectedStatusOption.Replace(" ", string.Empty, StringComparison.Ordinal);
            if (Enum.TryParse<AlertStatus>(normalizedStatus, ignoreCase: true, out var status))
            {
                query = query.Where(a => a.Status == status);
            }
        }

        // 4. Time Range filter
        var cutoff = SelectedTimeRange switch
        {
            "Last 1h" => DateTimeOffset.Now.AddHours(-1),
            "Last 6h" => DateTimeOffset.Now.AddHours(-6),
            "Last 24h" => DateTimeOffset.Now.AddHours(-24),
            "Last 7d" => DateTimeOffset.Now.AddDays(-7),
            _ => DateTimeOffset.MinValue
        };
        if (cutoff > DateTimeOffset.MinValue)
        {
            query = query.Where(a => a.Timestamp >= cutoff);
        }

        // 5. Case-insensitive text search across all key fields
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var term = SearchText.Trim();
            query = query.Where(a =>
                a.AlertId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.DetectionType.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.RuleOrModelName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.SourceComponentDisplay.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.SourceIp.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.DestinationIp.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.RelatedFlowId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (a.Explanation?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var matched = query.OrderByDescending(a => a.Timestamp).ToList();

        FilteredAlerts.Clear();
        foreach (var row in matched) FilteredAlerts.Add(row);

        HasNoMatchingAlerts = FilteredAlerts.Count == 0;

        if (FilteredAlerts.Count == 0)
        {
            SelectedAlert = null;
        }
        else if (SelectedAlert is null || !FilteredAlerts.Any(a => a.AlertId == SelectedAlert.AlertId))
        {
            SelectedAlert = FilteredAlerts[0];
        }
    }

    [RelayCommand]
    private void FilterBySeverityCard(string severity)
    {
        SelectedSeverityOption = SelectedSeverityOption.Equals(severity, StringComparison.OrdinalIgnoreCase)
            ? "All Severities"
            : severity;
    }

    [RelayCommand]
    private void ClearFilters()
    {
        _suppressAutoFilter = true;
        SearchText = string.Empty;
        SelectedSourceOption = "All Sources";
        SelectedSeverityOption = "All Severities";
        SelectedStatusOption = "All Statuses";
        SelectedTimeRange = "Last 24h";
        _suppressAutoFilter = false;
        ApplyLocalFilters();
    }

    [RelayCommand]
    private async Task SaveAlertStatusAsync()
    {
        if (SelectedAlert is null) return;
        try
        {
            var ok = await _api.UpdateAlertStatusAsync(SelectedAlert.AlertId, EditableAlertStatus);
            if (ok)
            {
                SelectedAlert.Status = EditableAlertStatus;
                StatusBannerMessage = $"Alert {SelectedAlert.AlertId} status updated to {SelectedAlert.StatusDisplay}.";
                ApplyLocalFilters();
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to persist alert status: {ex.Message}";
        }
    }

    [RelayCommand]
    private void InvestigateSelectedAlert()
    {
        if (SelectedAlert is null) return;
        _navigation.NavigateTo(SocPage.IncidentInvestigation, SelectedAlert.RelatedIncidentId ?? "#INC-2026-1147");
    }

    [RelayCommand]
    private void ExportAlerts()
    {
        try
        {
            var saved = _export.ExportAlertsToCsv(FilteredAlerts);
            if (!string.IsNullOrWhiteSpace(saved))
                StatusBannerMessage = $"Exported {FilteredAlerts.Count} alerts to {saved}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"CSV export failed: {ex.Message}";
        }
    }
}
