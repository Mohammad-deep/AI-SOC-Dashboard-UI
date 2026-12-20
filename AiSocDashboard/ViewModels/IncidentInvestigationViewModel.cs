using System.Collections.ObjectModel;
using AiSocDashboard.Models;
using AiSocDashboard.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AiSocDashboard.ViewModels;

public sealed partial class IncidentInvestigationViewModel : ViewModelBase
{
    private readonly ISocApiService _api;
    private readonly INavigationService _navigation;
    private readonly IReportExportService _export;
    private readonly SocConfiguration _config;

    [ObservableProperty] private IncidentRecord? _currentIncident;
    [ObservableProperty] private IncidentStatus _selectedIncidentStatus = IncidentStatus.Investigating;
    [ObservableProperty] private string _selectedSubTab = "Overview";
    [ObservableProperty] private string _newNoteText = string.Empty;

    public ObservableCollection<IncidentRecord> AllIncidents { get; } = [];
    public ObservableCollection<IncidentTimelineEvent> TimelineEvents { get; } = [];
    public ObservableCollection<SecurityAlert> RelatedAlerts { get; } = [];
    public ObservableCollection<NetworkFlowRecord> RelatedFlows { get; } = [];
    public ObservableCollection<IncidentEvidenceItem> EvidenceItems { get; } = [];
    public ObservableCollection<AnalystNote> AnalystNotes { get; } = [];

    public ObservableCollection<IncidentStatus> AvailableIncidentStatuses { get; } =
    [
        IncidentStatus.New,
        IncidentStatus.Investigating,
        IncidentStatus.ConfirmedAttack,
        IncidentStatus.Resolved,
        IncidentStatus.FalsePositive
    ];

    public ObservableCollection<string> SubTabs { get; } =
        ["Overview", "Related Alerts", "Network Flows", "Timeline", "Evidence", "Notes"];

    public IncidentInvestigationViewModel(
        ISocApiService api,
        INavigationService navigation,
        IReportExportService export,
        SocConfiguration config)
    {
        _api = api;
        _navigation = navigation;
        _export = export;
        _config = config;
    }

    public override async Task InitializeAsync(string? contextId = null)
    {
        if (IsLoading) return;
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var incidents = await _api.GetIncidentsAsync();
            IsDemoData = _api.IsUsingDemoData || incidents.Any(i => i.IsDemoData);

            AllIncidents.Clear();
            foreach (var inc in incidents) AllIncidents.Add(inc);

            IncidentRecord? target = null;
            if (!string.IsNullOrWhiteSpace(contextId))
                target = AllIncidents.FirstOrDefault(i => i.IncidentId.Equals(contextId, StringComparison.OrdinalIgnoreCase));

            target ??= AllIncidents.FirstOrDefault();
            LoadIncidentIntoWorkspace(target);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load incident investigation workspace: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnCurrentIncidentChanged(IncidentRecord? value)
    {
        if (value is not null)
            PopulateCollections(value);
    }

    private void LoadIncidentIntoWorkspace(IncidentRecord? incident)
    {
        CurrentIncident = incident;
        if (incident is not null)
            PopulateCollections(incident);
    }

    private void PopulateCollections(IncidentRecord incident)
    {
        SelectedIncidentStatus = incident.Status;

        TimelineEvents.Clear();
        foreach (var ev in incident.Timeline.OrderBy(t => t.Timestamp)) TimelineEvents.Add(ev);

        RelatedAlerts.Clear();
        foreach (var al in incident.RelatedAlerts) RelatedAlerts.Add(al);

        RelatedFlows.Clear();
        foreach (var fl in incident.RelatedFlows) RelatedFlows.Add(fl);

        EvidenceItems.Clear();
        foreach (var evd in incident.EvidenceItems) EvidenceItems.Add(evd);

        AnalystNotes.Clear();
        foreach (var note in incident.Notes) AnalystNotes.Add(note);
    }

    [RelayCommand]
    private void SelectSubTab(string tabName)
    {
        if (!string.IsNullOrWhiteSpace(tabName))
            SelectedSubTab = tabName;
    }

    [RelayCommand]
    private void GoBackToAlerts() => _navigation.NavigateTo(SocPage.AlertsDetection);

    [RelayCommand]
    private async Task UpdateIncidentStatusAsync()
    {
        if (CurrentIncident is null) return;
        try
        {
            var ok = await _api.UpdateIncidentStatusAsync(CurrentIncident.IncidentId, SelectedIncidentStatus);
            if (ok)
            {
                CurrentIncident.Status = SelectedIncidentStatus;
                PopulateCollections(CurrentIncident);
                StatusBannerMessage = $"Analyst action recorded: {CurrentIncident.IncidentId} marked as {CurrentIncident.StatusDisplay}.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to update incident status: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task AddNoteAsync()
    {
        if (CurrentIncident is null || string.IsNullOrWhiteSpace(NewNoteText)) return;
        try
        {
            var note = await _api.AddIncidentNoteAsync(CurrentIncident.IncidentId, NewNoteText.Trim(), _config.AnalystName);
            NewNoteText = string.Empty;
            PopulateCollections(CurrentIncident);
            StatusBannerMessage = $"Analyst note {note.NoteId} appended to timeline.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not add note: {ex.Message}";
        }
    }

    [RelayCommand]
    private void GenerateIncidentReport()
    {
        if (CurrentIncident is null) return;
        try
        {
            var saved = _export.ExportIncidentReport(CurrentIncident);
            if (!string.IsNullOrWhiteSpace(saved))
                StatusBannerMessage = $"Incident report exported to {saved}";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to generate incident report: {ex.Message}";
        }
    }
}
