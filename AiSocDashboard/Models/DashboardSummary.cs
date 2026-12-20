namespace AiSocDashboard.Models;

public sealed class DashboardSummary
{
    public long PacketsSeen { get; init; }
    public long PacketsProcessed { get; init; }
    public long TotalFlows { get; init; }
    public long ActiveFlows { get; init; }
    public double TotalFlowsDeltaPct { get; init; }
    public int ActiveAlerts { get; init; }
    public double ActiveAlertsDeltaPct { get; init; }
    public int CriticalAlerts { get; init; }
    public double CriticalAlertsDeltaPct { get; init; }
    public int? AiDetections { get; init; }
    public double? AiDetectionsDeltaPct { get; init; }
    public double SecurityPostureScore { get; init; }
    public string SecurityPostureLabel { get; init; } = "Secure";
    public long CaptureErrors { get; init; }
    public long ProcessingErrors { get; init; }
    public bool BackendConnected { get; init; }
    public DateTimeOffset LastUpdated { get; init; } = DateTimeOffset.Now;
    public bool IsDemoData { get; init; } = true;

    public List<double> TotalFlowsSparkline { get; init; } = [];
    public List<double> ActiveAlertsSparkline { get; init; } = [];
    public List<double> CriticalAlertsSparkline { get; init; } = [];
    public List<double> AiDetectionsSparkline { get; init; } = [];
    public List<ModuleHealthStatus> ModuleStatuses { get; init; } = [];
    public AlertSeveritySummary SeverityDistribution { get; init; } = new();
    public List<SecurityAlert> RecentAlerts { get; init; } = [];
    public List<PostureCheckItem> PostureChecks { get; init; } = [];

    public string TotalFlowsFormatted => TotalFlows >= 1_000 ? $"{TotalFlows / 1_000.0:F1}K" : TotalFlows.ToString("N0");
    public string AiDetectionsFormatted => AiDetections.HasValue ? AiDetections.Value.ToString("N0") : "Not Available";
    public string AiDeltaFormatted => AiDetectionsDeltaPct.HasValue ? $"+{AiDetectionsDeltaPct.Value:F1}%" : "Not Available";
}

public sealed class PostureCheckItem
{
    public required string Label { get; init; }
    public bool IsHealthy { get; init; }
    public string StatusNote { get; init; } = string.Empty;
}

public sealed class CtuValidationReferenceRow
{
    public required string Dataset { get; init; }
    public int FlowsAnalyzed { get; init; }
    public int AlertsGenerated { get; init; }
    public required string ObservedNote { get; init; }
}
