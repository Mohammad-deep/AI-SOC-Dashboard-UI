using AiSocDashboard.Models;

namespace AiSocDashboard.Services;

public sealed class BackendHealthStatus
{
    public bool IsConnected { get; init; }
    public bool IsDemoMode { get; init; }
    public required string StatusText { get; init; }
    public string? ErrorDetail { get; init; }
    public DateTimeOffset CheckedAt { get; init; } = DateTimeOffset.Now;
}

/// <summary>
/// Asynchronous REST API contract matching the local Python FastAPI backend (http://127.0.0.1:8000).
/// The WPF desktop client strictly consumes these endpoints and never embeds
/// packet capture, flow extraction, or ML training/inference logic.
/// </summary>
public interface ISocApiService
{
    bool IsUsingDemoData { get; }
    bool IsBackendHealthy { get; }
    string? LastBackendError { get; }

    event EventHandler<BackendHealthStatus>? BackendHealthChanged;

    // Health & Components
    Task<BackendHealthStatus> CheckHealthAsync(CancellationToken ct = default);
    Task<List<ModuleHealthStatus>> GetComponentsAsync(CancellationToken ct = default);

    // Overview & Traffic
    Task<DashboardSummary> GetDashboardSummaryAsync(CancellationToken ct = default);
    Task<PagedResult<NetworkFlowRecord>> GetTrafficFlowsAsync(string? search, string? protocol, int page, int pageSize, CancellationToken ct = default);
    Task<List<ProtocolDistributionItem>> GetProtocolDistributionAsync(CancellationToken ct = default);
    Task<List<TrafficRatePoint>> GetTrafficHistoryAsync(string timeframe = "1h", CancellationToken ct = default);
    Task<CaptureStatusSnapshot> GetCaptureStatusAsync(CancellationToken ct = default);
    Task<CaptureStatusSnapshot> StartCaptureAsync(string interfaceName, CancellationToken ct = default);
    Task<CaptureStatusSnapshot> StopCaptureAsync(CancellationToken ct = default);

    // Offline PCAP workflow (isolated from Live Capture totals)
    Task<OfflinePcapAnalysisResult> AnalyzeOfflinePcapAsync(string filePath, IProgress<int>? progress = null, CancellationToken ct = default);

    // Alerts
    Task<List<SecurityAlert>> GetAlertsAsync(AlertQueryFilter? filter = null, CancellationToken ct = default);
    Task<SecurityAlert?> GetAlertByIdAsync(string alertId, CancellationToken ct = default);
    Task<AlertSeveritySummary> GetAlertsSummaryAsync(CancellationToken ct = default);
    Task<bool> UpdateAlertStatusAsync(string alertId, AlertStatus newStatus, CancellationToken ct = default);

    // Incidents
    Task<List<IncidentRecord>> GetIncidentsAsync(CancellationToken ct = default);
    Task<IncidentRecord?> GetIncidentByIdAsync(string incidentId, CancellationToken ct = default);
    Task<List<IncidentTimelineEvent>> GetIncidentTimelineAsync(string incidentId, CancellationToken ct = default);
    Task<AnalystNote> AddIncidentNoteAsync(string incidentId, string content, string author, CancellationToken ct = default);
    Task<bool> UpdateIncidentStatusAsync(string incidentId, IncidentStatus newStatus, CancellationToken ct = default);

    // AI Analysis
    Task<List<AiAnalysisResult>> GetAiResultsAsync(CancellationToken ct = default);
    Task<AiAnalysisResult?> GetAiResultByIdAsync(string resultId, CancellationToken ct = default);
    Task<AiStatisticsSnapshot> GetAiStatisticsAsync(CancellationToken ct = default);

    // SIEM & Reports
    Task<List<SiemEventRecord>> GetSiemEventsAsync(string? search = null, DetectionSourceCategory? source = null, AlertSeverity? severity = null, CancellationToken ct = default);
    Task<List<SiemCorrelationGroup>> GetSiemCorrelationsAsync(CancellationToken ct = default);
    Task<SiemAnalyticsSnapshot> GetSiemStatisticsAsync(CancellationToken ct = default);
    Task<List<GeneratedReportRecord>> GetReportsAsync(CancellationToken ct = default);
    Task<GeneratedReportRecord> GenerateReportAsync(ReportGenerationRequest request, CancellationToken ct = default);

    // Reference validation data (CTU-IDSEVAL-6)
    IReadOnlyList<CtuValidationReferenceRow> GetCtuValidationReference();
}
