namespace AiSocDashboard.Models;

/// <summary>
/// Represents an inference output returned by the AI Team Backend.
/// Enforces strict separation between Binary Classification, Attack Class, Anomaly Score, and Model Confidence.
/// Missing values are nullable and explicitly rendered as "Not Available".
/// </summary>
public sealed class AiAnalysisResult
{
    public required string ResultId { get; init; }
    public required string FlowId { get; init; }
    public required string SourceIp { get; init; }
    public required string DestinationIp { get; init; }
    public bool IsSuspicious { get; init; }
    public string BinaryClassificationLabel => IsSuspicious ? "Suspicious Behavior Detected" : "Normal";
    public string? PredictedClass { get; init; }

    /// <summary>
    /// Independent anomaly score (0.0 - 1.0). Never mapped directly to Alert Severity.
    /// </summary>
    public double? AnomalyScore { get; init; }

    /// <summary>
    /// Independent model confidence (0 - 100%). Never mapped directly to Alert Severity.
    /// </summary>
    public double? ModelConfidencePercent { get; init; }

    public string? ModelVersion { get; init; }
    public DateTimeOffset PredictionTimestamp { get; init; }
    public string? Explanation { get; init; }
    public bool IsDemoData { get; init; } = true;

    public List<FeatureContributionItem> TopFeatures { get; init; } = [];
    public AiVsRulesComparison? RulesComparison { get; init; }

    public string PredictedClassDisplay => string.IsNullOrWhiteSpace(PredictedClass) ? "Not Available" : PredictedClass;
    public string AnomalyScoreDisplay => AnomalyScore.HasValue ? $"{AnomalyScore.Value:F2}" : "Not Available";
    public string ModelConfidenceDisplay => ModelConfidencePercent.HasValue ? $"{ModelConfidencePercent.Value:F1}%" : "Not Available";
    public string ModelVersionDisplay => string.IsNullOrWhiteSpace(ModelVersion) ? "Not Available" : ModelVersion;
    public string ExplanationDisplay => string.IsNullOrWhiteSpace(Explanation) ? "Not Available" : Explanation;
    public string TimestampDisplay => PredictionTimestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}

public sealed class FeatureContributionItem
{
    public required string FeatureName { get; init; }
    public double NormalizedImportance { get; init; } // 0.0 - 1.0
    public required string ObservedValue { get; init; }
    public double PercentageWidth => Math.Clamp(NormalizedImportance * 100.0, 0, 100);
    public string ScoreDisplay => $"{NormalizedImportance:F2}";
}

public sealed class AiVsRulesComparison
{
    public required string FlowId { get; init; }
    public required string ExistingRulesResult { get; init; }
    public bool ExistingRulesTriggered { get; init; }
    public required string AnomalyRulesStatus { get; init; } // e.g., "Planned / In Progress (Not Operational)"
    public required string AiModelResult { get; init; }
    public bool AiModelFlagged { get; init; }
    public AiAgreementState Agreement { get; init; }
    public string? SupportingEvidence { get; init; }

    public string AgreementDisplay => Agreement switch
    {
        AiAgreementState.Agreement => "Agreement (Both Detected)",
        AiAgreementState.Disagreement => "Disagreement (Review Required)",
        AiAgreementState.Partial => "Partial Match",
        _ => "Not Available"
    };

    public string SupportingEvidenceDisplay => string.IsNullOrWhiteSpace(SupportingEvidence) ? "Not Available" : SupportingEvidence;
}

public sealed class AiStatisticsSnapshot
{
    public int TotalEvaluatedFlows { get; init; }
    public int SuspiciousPredictions { get; init; }
    public int NormalPredictions { get; init; }
    public double? AverageConfidencePercent { get; init; }
    public List<string> SupportedAttackClasses { get; init; } = [];
    public List<DetectionHistoryPoint> History { get; init; } = [];
    public bool IsDemoData { get; init; } = true;
}

public sealed class DetectionHistoryPoint
{
    public required string TimeLabel { get; init; }
    public int AiDetections { get; init; }
    public int RuleDetections { get; init; }
}
