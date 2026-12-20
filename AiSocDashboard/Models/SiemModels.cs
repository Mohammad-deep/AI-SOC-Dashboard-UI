namespace AiSocDashboard.Models;

public sealed class SiemEventRecord
{
    public required string EventId { get; init; }
    public DateTimeOffset Timestamp { get; init; }
    public required string SourceComponent { get; init; }
    public DetectionSourceCategory SourceCategory { get; init; }
    public required string EventType { get; init; }
    public AlertSeverity Severity { get; init; }
    public required string SourceIp { get; init; }
    public required string DestinationIp { get; init; }
    public string? RelatedFlowId { get; init; }
    public string? RelatedIncidentId { get; init; }
    public required string Summary { get; init; }
    public bool IsDemoData { get; init; } = true;

    public string TimeDisplay => Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
    public string SeverityDisplay => Severity.ToString();
    public string RelatedIncidentDisplay => string.IsNullOrWhiteSpace(RelatedIncidentId) ? "None" : RelatedIncidentId;
}

public sealed class SiemCorrelationGroup
{
    public required string CorrelationId { get; init; }
    public required string Title { get; init; }
    public required string RelatedIncidentId { get; init; }
    public AlertSeverity Severity { get; init; }
    public int CorrelatedEventCount { get; init; }
    public int CorrelatedFlowCount { get; init; }
    public required string InvolvedSources { get; init; }
    public required string Description { get; init; }
    public DateTimeOffset LastUpdated { get; init; }

    public string LastUpdatedDisplay => LastUpdated.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}

public sealed class DetectionTypeCount
{
    public required string Category { get; init; }
    public int Count { get; init; }
}

public sealed class AlertsOverTimePoint
{
    public required string TimeLabel { get; init; }
    public int AlertCount { get; init; }
}

public sealed class SiemAnalyticsSnapshot
{
    public ModuleOperationalStatus SiemModuleStatus { get; init; } = ModuleOperationalStatus.Planned;
    public required string IntegrationStatusMessage { get; init; }
    public List<AlertsOverTimePoint> AlertsOverTime { get; init; } = [];
    public AlertSeveritySummary SeverityDistribution { get; init; } = new();
    public List<DetectionTypeCount> DetectionTypes { get; init; } = [];
    public int TotalEventsIndexed { get; init; }
    public int CorrelatedIncidentsCount { get; init; }
    public bool IsDemoData { get; init; } = true;
}

public sealed class GeneratedReportRecord
{
    public required string ReportId { get; init; }
    public required string Title { get; init; }
    public ReportType ReportType { get; init; }
    public ExportFormat Format { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
    public required string DateRange { get; init; }
    public required string Summary { get; init; }
    public bool IsDemoData { get; init; } = true;

    public string FormatDisplay => Format.ToString().ToUpperInvariant();
    public string GeneratedAtDisplay => GeneratedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
}

public sealed class ReportGenerationRequest
{
    public ReportType ReportType { get; init; }
    public ExportFormat Format { get; init; }
    public required string DateRange { get; init; }
    public string? RelatedIncidentId { get; init; }
}
