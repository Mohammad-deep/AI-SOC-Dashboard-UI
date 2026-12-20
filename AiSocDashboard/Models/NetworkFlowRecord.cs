namespace AiSocDashboard.Models;

/// <summary>
/// The 8 identifying Flow Metadata fields (NOT predictive ML features).
/// Kept structurally and visually separate from the 18 Calculated ML Features.
/// </summary>
public sealed class FlowMetadata
{
    public required string FlowId { get; init; }
    public required string SourceIp { get; init; }
    public required string DestinationIp { get; init; }
    public int SourcePort { get; init; }
    public int DestinationPort { get; init; }
    public required string Protocol { get; init; }
    public DateTimeOffset FlowStartTime { get; init; }
    public DateTimeOffset? FlowEndTime { get; init; }

    public string FlowStartDisplay => FlowStartTime.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff");
    public string FlowEndDisplay => FlowEndTime.HasValue
        ? FlowEndTime.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss.fff")
        : "Active / Not Available";
}

/// <summary>
/// The 18 Calculated ML Flow Features matching flow_engine_validated.py / flow_engine_v2.py (26 total columns = 8 metadata + 18 features).
/// </summary>
public sealed class FlowCalculatedFeatures
{
    public double FlowDurationSeconds { get; init; }
    public long TotalFwdPackets { get; init; }
    public long TotalBwdPackets { get; init; }
    public long TotalLengthFwdBytes { get; init; }
    public long TotalLengthBwdBytes { get; init; }
    public double FlowBytesPerSec { get; init; }
    public double FlowPacketsPerSec { get; init; }
    public double FlowIatMeanMs { get; init; }
    public double FlowIatStdMs { get; init; }
    public double FwdPacketsPerSec { get; init; }
    public double BwdPacketsPerSec { get; init; }
    public double PacketLengthMean { get; init; }
    public double PacketLengthStd { get; init; }
    public int SynFlagCount { get; init; }
    public int AckFlagCount { get; init; }
    public int FinFlagCount { get; init; }
    public int RstFlagCount { get; init; }
    public int PshFlagCount { get; init; }
}

/// <summary>
/// Unified network flow record combining separated Metadata (8 fields) and Calculated Features (18 fields),
/// plus provenance tracking (Live vs Offline PCAP, Dataset Label Provenance).
/// </summary>
public sealed class NetworkFlowRecord
{
    public required FlowMetadata Metadata { get; init; }
    public required FlowCalculatedFeatures Features { get; init; }
    public string FlowStatus { get; init; } = "Active";
    public DataSourceProvenance Provenance { get; init; } = DataSourceProvenance.DemoMock;
    public DatasetLabelProvenance DatasetLabel { get; init; } = DatasetLabelProvenance.UnknownUnverified;
    public string? DatasetOrigin { get; init; }
    public bool IsDemoData { get; init; } = true;

    // Convenience read-only projections for DataGrid binding & sorting
    public string FlowId => Metadata.FlowId;
    public string SourceIp => Metadata.SourceIp;
    public string DestinationIp => Metadata.DestinationIp;
    public int SourcePort => Metadata.SourcePort;
    public int DestinationPort => Metadata.DestinationPort;
    public string PortsDisplay => $"{Metadata.SourcePort} -> {Metadata.DestinationPort}";
    public string Protocol => Metadata.Protocol;
    public double DurationSeconds => Features.FlowDurationSeconds;
    public string DurationDisplay => $"{Features.FlowDurationSeconds:F2}s";
    public long TotalPackets => Features.TotalFwdPackets + Features.TotalBwdPackets;
    public string FwdBwdPacketsDisplay => $"{Features.TotalFwdPackets} / {Features.TotalBwdPackets}";
    public long TotalBytes => Features.TotalLengthFwdBytes + Features.TotalLengthBwdBytes;
    public string FwdBwdBytesDisplay => $"{FormatBytes(Features.TotalLengthFwdBytes)} / {FormatBytes(Features.TotalLengthBwdBytes)}";
    public string TotalBytesFormatted => FormatBytes(TotalBytes);

    public string ProvenanceLabel => Provenance switch
    {
        DataSourceProvenance.LiveCapture => "Live Capture",
        DataSourceProvenance.OfflinePcap => "Offline PCAP",
        DataSourceProvenance.DemoMock => "Demo / Mock",
        _ => Provenance.ToString()
    };

    public string DatasetLabelDisplay => DatasetLabel switch
    {
        DatasetLabelProvenance.Background => "BACKGROUND",
        DatasetLabelProvenance.Benign => "BENIGN",
        DatasetLabelProvenance.Suspicious => "SUSPICIOUS (Review Needed)",
        DatasetLabelProvenance.MaliciousConfirmed => "CONFIRMED MALICIOUS",
        _ => "UNVERIFIED"
    };

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1_048_576) return $"{bytes / 1_048_576.0:F1} MB";
        if (bytes >= 1_024) return $"{bytes / 1_024.0:F1} KB";
        return $"{bytes} B";
    }
}
