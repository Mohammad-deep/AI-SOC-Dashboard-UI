using CommunityToolkit.Mvvm.ComponentModel;

namespace AiSocDashboard.Models;

public sealed partial class IncidentRecord : ObservableObject
{
    public required string IncidentId { get; init; }
    public required string Title { get; init; }
    public required string Summary { get; init; }
    public AlertSeverity Severity { get; init; }

    [ObservableProperty]
    private IncidentStatus _status = IncidentStatus.Investigating;

    public required string DetectedBy { get; init; }
    public List<string> AffectedHosts { get; init; } = [];
    public DateTimeOffset FirstSeen { get; init; }
    public DateTimeOffset LastSeen { get; init; }

    /// <summary>
    /// Kept strictly separate from AlertSeverity. Nullable when AI backend did not score this incident.
    /// </summary>
    public double? AiConfidencePercent { get; init; }

    /// <summary>
    /// Kept strictly separate from both AlertSeverity and AiConfidencePercent.
    /// </summary>
    public double? AiAnomalyScore { get; init; }

    public VerificationState VerificationState { get; set; } = VerificationState.SuspiciousReviewNeeded;
    public bool IsDemoData { get; init; } = true;

    public List<SecurityAlert> RelatedAlerts { get; init; } = [];
    public List<NetworkFlowRecord> RelatedFlows { get; init; } = [];
    public List<IncidentTimelineEvent> Timeline { get; init; } = [];
    public List<IncidentEvidenceItem> EvidenceItems { get; init; } = [];
    public List<AnalystNote> Notes { get; init; } = [];

    public string FirstSeenDisplay => FirstSeen.ToLocalTime().ToString("yyyy-MM-dd hh:mm:ss tt");
    public string LastSeenDisplay => LastSeen.ToLocalTime().ToString("yyyy-MM-dd hh:mm:ss tt");
    public string AffectedHostsDisplay => AffectedHosts.Count > 0 ? string.Join(", ", AffectedHosts) : "Not Available";
    public string AiConfidenceDisplay => AiConfidencePercent.HasValue ? $"{AiConfidencePercent.Value:F1}%" : "Not Available";
    public string AiAnomalyScoreDisplay => AiAnomalyScore.HasValue ? $"{AiAnomalyScore.Value:F2}" : "Not Available";
    public string SeverityDisplay => Severity.ToString();
    public string StatusDisplay => Status switch
    {
        IncidentStatus.New => "New",
        IncidentStatus.Investigating => "Investigating",
        IncidentStatus.ConfirmedAttack => "Confirmed Attack",
        IncidentStatus.Resolved => "Resolved",
        IncidentStatus.FalsePositive => "False Positive",
        _ => Status.ToString()
    };
}

public sealed class IncidentTimelineEvent
{
    public DateTimeOffset Timestamp { get; init; }
    public required string Title { get; init; }
    public required string Source { get; init; }
    public required string Description { get; init; }
    public string Category { get; init; } = "System"; // Network, Rule, AI, Correlation, Analyst

    public string TimeDisplay => Timestamp.ToLocalTime().ToString("hh:mm:ss tt");
}

public sealed class IncidentEvidenceItem
{
    public required string EvidenceId { get; init; }
    public required string Title { get; init; }
    public required string SourceComponent { get; init; }
    public required string ProtocolInfo { get; init; }
    public DateTimeOffset CapturedAt { get; init; }
    public required string Explanation { get; init; }
    public required string RawFeaturesSummary { get; init; }

    public string TimestampDisplay => CapturedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}

public sealed class AnalystNote
{
    public required string NoteId { get; init; }
    public required string Author { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public required string Content { get; init; }

    public string CreatedAtDisplay => CreatedAt.ToLocalTime().ToString("yyyy-MM-dd hh:mm:ss tt");
}
