using CommunityToolkit.Mvvm.ComponentModel;

namespace AiSocDashboard.Models;

public sealed partial class SecurityAlert : ObservableObject
{
    public required string AlertId { get; init; }
    public DateTimeOffset Timestamp { get; init; }
    public AlertSeverity Severity { get; init; }
    public required string DetectionType { get; init; }
    public required string RuleOrModelName { get; init; }
    public DetectionSourceCategory SourceCategory { get; init; }
    public required string SourceComponentDisplay { get; init; }
    public required string SourceIp { get; init; }
    public required string DestinationIp { get; init; }
    public int SourcePort { get; init; }
    public int DestinationPort { get; init; }
    public required string Protocol { get; init; }
    public required string RelatedFlowId { get; init; }
    public string? RelatedIncidentId { get; init; }
    public string? Explanation { get; init; }
    public string? EvidenceSummary { get; init; }
    public VerificationState VerificationState { get; set; } = VerificationState.SuspiciousReviewNeeded;
    public DatasetLabelProvenance DatasetLabel { get; init; } = DatasetLabelProvenance.UnknownUnverified;
    public DataSourceProvenance Provenance { get; init; } = DataSourceProvenance.DemoMock;
    public bool IsDemoData { get; init; } = true;

    [ObservableProperty]
    private AlertStatus _status = AlertStatus.New;

    public string TimeDisplay => Timestamp.ToLocalTime().ToString("hh:mm:ss tt");
    public string FullTimestampDisplay => Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
    public string SeverityDisplay => Severity.ToString();
    public string StatusDisplay => Status switch
    {
        AlertStatus.New => "New",
        AlertStatus.Investigating => "Investigating",
        AlertStatus.Resolved => "Resolved",
        AlertStatus.FalsePositive => "False Positive",
        _ => Status.ToString()
    };

    public string VerificationDisplay => VerificationState switch
    {
        VerificationState.SuspiciousReviewNeeded => "Suspicious / Review-Needed",
        VerificationState.Confirmed => "Confirmed (Analyst Verified)",
        _ => "Unverified"
    };

    public string ExplanationDisplay => string.IsNullOrWhiteSpace(Explanation) ? "Not Available" : Explanation;
    public string EvidenceDisplay => string.IsNullOrWhiteSpace(EvidenceSummary) ? "Not Available" : EvidenceSummary;
}

public sealed class AlertSeveritySummary
{
    public int CriticalCount { get; init; }
    public int HighCount { get; init; }
    public int MediumCount { get; init; }
    public int LowCount { get; init; }
    public int TotalCount => CriticalCount + HighCount + MediumCount + LowCount;

    public double CriticalPct => TotalCount == 0 ? 0 : Math.Round(CriticalCount * 100.0 / TotalCount, 1);
    public double HighPct => TotalCount == 0 ? 0 : Math.Round(HighCount * 100.0 / TotalCount, 1);
    public double MediumPct => TotalCount == 0 ? 0 : Math.Round(MediumCount * 100.0 / TotalCount, 1);
    public double LowPct => TotalCount == 0 ? 0 : Math.Round(LowCount * 100.0 / TotalCount, 1);
}

public sealed class AlertQueryFilter
{
    public string? SearchText { get; set; }
    public DetectionSourceCategory? SourceCategory { get; set; }
    public AlertSeverity? Severity { get; set; }
    public AlertStatus? Status { get; set; }
    public string TimeRange { get; set; } = "Last 24h";
}
