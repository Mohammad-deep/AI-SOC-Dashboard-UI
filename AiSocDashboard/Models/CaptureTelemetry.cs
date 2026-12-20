namespace AiSocDashboard.Models;

public sealed class CaptureStatusSnapshot
{
    public string InterfaceName { get; set; } = "eth1";
    public CaptureState State { get; set; } = CaptureState.Stopped;
    public bool BackendSupportsStartStop { get; set; } = true;
    public DateTimeOffset? CaptureStartTime { get; set; }
    public DateTimeOffset LastUpdateTime { get; set; } = DateTimeOffset.Now;
    public long PacketsSeen { get; set; }
    public long PacketsProcessed { get; set; }
    public long PacketsIgnored { get; set; }
    public long ActiveFlows { get; set; }
    public long CompletedFlows { get; set; }
    public long OutOfOrderPackets { get; set; }
    public long ProcessingErrors { get; set; }
    public long CaptureErrors { get; set; }
    public bool IsDemoData { get; set; } = true;
    public string? StatusMessage { get; set; }
}

public sealed class ProtocolDistributionItem
{
    public required string Protocol { get; init; }
    public long PacketCount { get; init; }
    public double Percentage { get; init; }
}

public sealed class TrafficRatePoint
{
    public required string TimeLabel { get; init; }
    public double IncomingKbps { get; init; }
    public double OutgoingKbps { get; init; }
    public double TotalTraffic { get; init; }
    public double SuspiciousTraffic { get; init; }
}

/// <summary>
/// Isolated Offline PCAP processing summary (offline_pcap_runner_v2.py workflow).
/// Counts here are NEVER merged into live monitoring totals.
/// </summary>
public sealed class OfflinePcapAnalysisResult
{
    public required string FileName { get; init; }
    public required string FilePath { get; init; }
    public required string RunnerEngine { get; init; }
    public DateTimeOffset ProcessedAt { get; init; }
    public string DatasetProfile { get; init; } = "CTU-IDSEVAL-6 Compatible";
    public long PacketsRead { get; init; }
    public long PacketsProcessed { get; init; }
    public long PacketsIgnored { get; init; }
    public long CompletedFlows { get; init; }
    public long ProtocolEventsGenerated { get; init; }
    public long ProcessingErrors { get; init; }
    public int RuleAlertsTriggered { get; init; }
    public string SummaryReport { get; init; } = string.Empty;
    public bool IsDemoData { get; init; } = true;
    public List<NetworkFlowRecord> Flows { get; init; } = [];
    public List<string> ProtocolEvents { get; init; } = [];
}

public sealed class PagedResult<T>
{
    public List<T> Items { get; init; } = [];
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public int TotalCount { get; init; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalCount / Math.Max(1, PageSize)));
    public bool IsDemoData { get; init; }
}
