using System.IO;
using AiSocDashboard.Models;

namespace AiSocDashboard.Services;

/// <summary>
/// Rich, deterministic cybersecurity mock data provider for Demo Mode and offline UI evaluation.
/// Every record is explicitly flagged with IsDemoData = true so demo telemetry is never mistaken for live security data.
/// Includes CTU-IDSEVAL-6 PortScan flows, the 4 implemented Rules Engine rules, nullable AI fields ("Not Available"),
/// and independent module states.
/// </summary>
public sealed class MockSocDataService
{
    private readonly List<NetworkFlowRecord> _liveFlows;
    private readonly List<SecurityAlert> _alerts;
    private readonly List<IncidentRecord> _incidents;
    private readonly List<AiAnalysisResult> _aiResults;
    private readonly List<SiemEventRecord> _siemEvents;
    private readonly List<SiemCorrelationGroup> _correlations;
    private readonly List<GeneratedReportRecord> _reports;
    private readonly CaptureStatusSnapshot _captureStatus;
    private readonly List<CtuValidationReferenceRow> _ctuValidationRows;

    public MockSocDataService()
    {
        var now = DateTimeOffset.Now;

        _ctuValidationRows =
        [
            new CtuValidationReferenceRow { Dataset = "CTU Benign", FlowsAnalyzed = 3994, AlertsGenerated = 0, ObservedNote = "Zero false-positive triggers on validated benign baseline" },
            new CtuValidationReferenceRow { Dataset = "CTU Malware_1", FlowsAnalyzed = 11670, AlertsGenerated = 0, ObservedNote = "Outside current 4 threshold rules (AI/Anomaly scope)" },
            new CtuValidationReferenceRow { Dataset = "CTU PortScan_1", FlowsAnalyzed = 1999, AlertsGenerated = 1, ObservedNote = "Triggered POSSIBLE_PORT_SCAN" },
            new CtuValidationReferenceRow { Dataset = "CTU PortScan_2", FlowsAnalyzed = 200, AlertsGenerated = 1, ObservedNote = "Triggered POSSIBLE_PORT_SCAN" },
            new CtuValidationReferenceRow { Dataset = "CTU PortScan_3", FlowsAnalyzed = 131148, AlertsGenerated = 1, ObservedNote = "Triggered POSSIBLE_PORT_SCAN" }
        ];

        _captureStatus = new CaptureStatusSnapshot
        {
            InterfaceName = "eth1",
            State = CaptureState.Running,
            BackendSupportsStartStop = true,
            CaptureStartTime = now.AddHours(-3).AddMinutes(-24),
            LastUpdateTime = now,
            PacketsSeen = 1_248_920,
            PacketsProcessed = 1_241_680,
            PacketsIgnored = 7_240,
            ActiveFlows = 2_140,
            CompletedFlows = 85_412,
            OutOfOrderPackets = 318,
            ProcessingErrors = 2,
            CaptureErrors = 0,
            IsDemoData = true,
            StatusMessage = "Demo telemetry stream active (simulated backend capture)"
        };

        _liveFlows = BuildMockFlows(now);
        _alerts = BuildMockAlerts(now);
        _aiResults = BuildMockAiResults(now);
        _incidents = BuildMockIncidents(now, _alerts, _liveFlows);
        _siemEvents = BuildMockSiemEvents(now);
        _correlations = BuildMockCorrelations(now);
        _reports = BuildMockReports(now);
    }

    public IReadOnlyList<CtuValidationReferenceRow> GetCtuValidationReference() => _ctuValidationRows;

    public List<ModuleHealthStatus> GetModuleStatuses()
    {
        var now = DateTimeOffset.Now;
        return
        [
            new ModuleHealthStatus
            {
                ModuleId = "packet-capture",
                Name = "Packet Capture",
                ComponentDetail = "Live Sniffer Target (eth1)",
                Status = _captureStatus.State == CaptureState.Running ? ModuleOperationalStatus.Connected : ModuleOperationalStatus.Disconnected,
                IsMocked = true,
                Notes = "Simulated in Demo Mode; awaiting live backend stream",
                LastChecked = now
            },
            new ModuleHealthStatus
            {
                ModuleId = "flow-engine",
                Name = "Flow Processing",
                ComponentDetail = "flow_engine_validated.py / v2 (26 cols)",
                Status = ModuleOperationalStatus.Operational,
                IsMocked = true,
                Notes = "8 metadata + 18 calculated ML features validated",
                LastChecked = now
            },
            new ModuleHealthStatus
            {
                ModuleId = "rules-engine",
                Name = "Existing Rules Engine",
                ComponentDetail = "4 rules (HIGH_PACKET_RATE, HIGH_BYTE_RATE, SYN_ACTIVITY, POSSIBLE_PORT_SCAN)",
                Status = ModuleOperationalStatus.Operational,
                IsMocked = true,
                Notes = "Validated against CTU-IDSEVAL-6 datasets",
                LastChecked = now
            },
            new ModuleHealthStatus
            {
                ModuleId = "anomaly-engine",
                Name = "Anomaly Detection",
                ComponentDetail = "anomaly_rules_engine.py",
                Status = ModuleOperationalStatus.InProgress,
                IsMocked = false,
                Notes = "Generic baseline anomaly engine under active development",
                LastChecked = now
            },
            new ModuleHealthStatus
            {
                ModuleId = "ai-detection",
                Name = "AI Detection",
                ComponentDetail = "AI Team Inference Backend",
                Status = ModuleOperationalStatus.Connected,
                IsMocked = true,
                Notes = "Consuming binary + attack class outputs (Demo Mode)",
                LastChecked = now
            },
            new ModuleHealthStatus
            {
                ModuleId = "siem",
                Name = "SIEM",
                ComponentDetail = "Correlation & Historical Event Store",
                Status = ModuleOperationalStatus.Planned,
                IsMocked = true,
                Notes = "Planned phase; UI schema & demo explorer ready",
                LastChecked = now
            }
        ];
    }

    public DashboardSummary GetDashboardSummary()
    {
        var severity = GetAlertsSummary();
        return new DashboardSummary
        {
            PacketsSeen = _captureStatus.PacketsSeen,
            PacketsProcessed = _captureStatus.PacketsProcessed,
            TotalFlows = 248_740,
            ActiveFlows = _captureStatus.ActiveFlows,
            TotalFlowsDeltaPct = 12.5,
            ActiveAlerts = _alerts.Count(a => a.Status is AlertStatus.New or AlertStatus.Investigating),
            ActiveAlertsDeltaPct = 8.0,
            CriticalAlerts = severity.CriticalCount,
            CriticalAlertsDeltaPct = 16.7,
            AiDetections = 15,
            AiDetectionsDeltaPct = 7.1,
            SecurityPostureScore = 98,
            SecurityPostureLabel = "Secure",
            CaptureErrors = _captureStatus.CaptureErrors,
            ProcessingErrors = _captureStatus.ProcessingErrors,
            BackendConnected = false,
            LastUpdated = DateTimeOffset.Now,
            IsDemoData = true,
            TotalFlowsSparkline = [180, 195, 188, 210, 226, 218, 235, 249],
            ActiveAlertsSparkline = [18, 20, 19, 23, 21, 25, 26, 28],
            CriticalAlertsSparkline = [3, 4, 4, 5, 4, 6, 5, 7],
            AiDetectionsSparkline = [9, 10, 11, 10, 12, 13, 14, 15],
            ModuleStatuses = GetModuleStatuses(),
            SeverityDistribution = severity,
            RecentAlerts = _alerts.OrderByDescending(a => a.Timestamp).Take(6).ToList(),
            PostureChecks =
            [
                new PostureCheckItem { Label = "Core Detection Pipelines Active (Demo)", IsHealthy = true },
                new PostureCheckItem { Label = "Existing Rules Engine Validated (4 Rules)", IsHealthy = true },
                new PostureCheckItem { Label = "Anomaly Engine & SIEM Pending Integration", IsHealthy = false, StatusNote = "In Progress / Planned" }
            ]
        };
    }

    public PagedResult<NetworkFlowRecord> GetTrafficFlows(string? search, string? protocol, int page, int pageSize)
    {
        IEnumerable<NetworkFlowRecord> query = _liveFlows;
        if (!string.IsNullOrWhiteSpace(protocol) && !protocol.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(f => f.Protocol.Equals(protocol, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(f =>
                f.FlowId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.SourceIp.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.DestinationIp.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.Protocol.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.SourcePort.ToString().Contains(term, StringComparison.OrdinalIgnoreCase) ||
                f.DestinationPort.ToString().Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var list = query.ToList();
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 5, 100);
        var paged = list.Skip((safePage - 1) * safePageSize).Take(safePageSize).ToList();

        return new PagedResult<NetworkFlowRecord>
        {
            Items = paged,
            Page = safePage,
            PageSize = safePageSize,
            TotalCount = list.Count,
            IsDemoData = true
        };
    }

    public List<ProtocolDistributionItem> GetProtocolDistribution() =>
    [
        new ProtocolDistributionItem { Protocol = "TCP", PacketCount = 774_330, Percentage = 62.0 },
        new ProtocolDistributionItem { Protocol = "UDP", PacketCount = 349_698, Percentage = 28.0 },
        new ProtocolDistributionItem { Protocol = "ICMP", PacketCount = 124_892, Percentage = 10.0 }
    ];

    public List<TrafficRatePoint> GetTrafficHistory(string timeframe)
    {
        // 36 granular telemetry points with organic peaks & micro-spikes (60K-135K Total, 15K-35K Suspicious)
        double[] totalSeries;
        double[] suspiciousSeries;
        Dictionary<int, string> anchorLabels;

        switch (timeframe)
        {
            case "6h":
                totalSeries =
                [
                    62, 68, 65, 74, 81, 76, 72, 84, 92, 88, 95, 104,
                    98, 91, 102, 110, 105, 99, 112, 118, 114, 122, 128, 121,
                    115, 124, 131, 126, 119, 112, 121, 129, 124, 118, 125, 122
                ];
                suspiciousSeries =
                [
                    16, 18, 17, 19, 22, 20, 18, 21, 24, 23, 25, 27,
                    24, 21, 25, 28, 26, 23, 27, 30, 28, 31, 33, 29,
                    26, 29, 34, 31, 28, 24, 27, 31, 29, 26, 28, 27
                ];
                anchorLabels = new() { [0] = "04:30", [9] = "06:00", [18] = "07:30", [27] = "09:00", [35] = "10:30" };
                break;

            case "24h":
                totalSeries =
                [
                    60, 64, 61, 66, 71, 68, 75, 82, 89, 96, 102, 98,
                    108, 116, 122, 118, 128, 134, 129, 121, 126, 132, 125, 118,
                    112, 119, 114, 106, 99, 104, 96, 88, 92, 84, 79, 83
                ];
                suspiciousSeries =
                [
                    15, 16, 15, 17, 19, 18, 20, 22, 24, 26, 28, 25,
                    27, 29, 32, 30, 33, 35, 32, 29, 31, 34, 30, 27,
                    25, 28, 26, 23, 21, 23, 20, 18, 19, 17, 16, 18
                ];
                anchorLabels = new() { [0] = "00:00", [9] = "06:00", [18] = "12:00", [27] = "18:00", [35] = "24:00" };
                break;

            case "7d":
                totalSeries =
                [
                    72, 78, 74, 82, 88, 84, 92, 99, 95, 106, 112, 108,
                    118, 124, 119, 128, 134, 127, 116, 122, 118, 126, 132, 129,
                    135, 128, 121, 114, 102, 96, 89, 82, 86, 79, 84, 88
                ];
                suspiciousSeries =
                [
                    17, 19, 18, 20, 22, 21, 23, 25, 24, 27, 29, 27,
                    30, 32, 29, 33, 35, 31, 28, 30, 27, 31, 33, 32,
                    34, 31, 29, 26, 22, 20, 18, 16, 18, 16, 17, 19
                ];
                anchorLabels = new() { [0] = "Mon", [6] = "Tue", [12] = "Wed", [18] = "Thu", [24] = "Fri", [30] = "Sat", [35] = "Sun" };
                break;

            default: // "1h"
                totalSeries =
                [
                    61, 68, 63, 72, 84, 79, 71, 82, 94, 88, 81, 93,
                    102, 97, 112, 106, 118, 114, 96, 104, 116, 109, 124, 134,
                    121, 108, 92, 84, 96, 108, 99, 111, 118, 114, 126, 121
                ];
                suspiciousSeries =
                [
                    17, 19, 16, 18, 22, 20, 18, 23, 28, 25, 21, 24,
                    27, 24, 29, 26, 31, 28, 22, 25, 29, 27, 33, 35,
                    29, 24, 20, 18, 23, 27, 24, 28, 31, 26, 29, 27
                ];
                anchorLabels = new() { [0] = "09:30", [9] = "09:45", [18] = "10:00", [27] = "10:15", [35] = "10:30" };
                break;
        }

        var points = new List<TrafficRatePoint>(totalSeries.Length);
        for (int i = 0; i < totalSeries.Length; i++)
        {
            double total = totalSeries[i];
            double incoming = Math.Round(total * 0.68, 1);
            double outgoing = Math.Round(total - incoming, 1);
            points.Add(new TrafficRatePoint
            {
                TimeLabel = anchorLabels.TryGetValue(i, out var lbl) ? lbl : string.Empty,
                IncomingKbps = incoming,
                OutgoingKbps = outgoing,
                TotalTraffic = total,
                SuspiciousTraffic = suspiciousSeries[i]
            });
        }

        return points;
    }

    public CaptureStatusSnapshot GetCaptureStatus()
    {
        if (_captureStatus.State == CaptureState.Running)
        {
            _captureStatus.LastUpdateTime = DateTimeOffset.Now;
            _captureStatus.PacketsSeen += 128;
            _captureStatus.PacketsProcessed += 126;
            _captureStatus.PacketsIgnored += 2;
        }

        return _captureStatus;
    }

    public CaptureStatusSnapshot StartCapture(string interfaceName)
    {
        _captureStatus.InterfaceName = string.IsNullOrWhiteSpace(interfaceName) ? "eth1" : interfaceName;
        _captureStatus.State = CaptureState.Running;
        _captureStatus.CaptureStartTime ??= DateTimeOffset.Now;
        _captureStatus.LastUpdateTime = DateTimeOffset.Now;
        _captureStatus.StatusMessage = $"Demo capture running on {_captureStatus.InterfaceName} (simulated)";
        return _captureStatus;
    }

    public CaptureStatusSnapshot StopCapture()
    {
        _captureStatus.State = CaptureState.Stopped;
        _captureStatus.LastUpdateTime = DateTimeOffset.Now;
        _captureStatus.StatusMessage = $"Demo capture stopped on {_captureStatus.InterfaceName}";
        return _captureStatus;
    }

    public async Task<OfflinePcapAnalysisResult> AnalyzeOfflinePcapAsync(string filePath, IProgress<int>? progress, CancellationToken ct)
    {
        for (var pct = 10; pct <= 100; pct += 15)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report(Math.Min(pct, 100));
            await Task.Delay(120, ct);
        }

        var fileName = Path.GetFileName(filePath);
        if (string.IsNullOrWhiteSpace(fileName)) fileName = "ctu_portscan_1_sample.pcapng";
        var now = DateTimeOffset.Now;

        var offlineFlows = new List<NetworkFlowRecord>
        {
            new()
            {
                Metadata = new FlowMetadata
                {
                    FlowId = "PCAP-9001",
                    SourceIp = "192.168.1.45",
                    DestinationIp = "10.0.0.12",
                    SourcePort = 54120,
                    DestinationPort = 22,
                    Protocol = "TCP",
                    FlowStartTime = now.AddMinutes(-12),
                    FlowEndTime = now.AddMinutes(-11).AddSeconds(-46)
                },
                Features = new FlowCalculatedFeatures
                {
                    FlowDurationSeconds = 13.84,
                    TotalFwdPackets = 186,
                    TotalBwdPackets = 4,
                    TotalLengthFwdBytes = 11_160,
                    TotalLengthBwdBytes = 240,
                    FlowBytesPerSec = 823.70,
                    FlowPacketsPerSec = 13.73,
                    FlowIatMeanMs = 72.8,
                    FlowIatStdMs = 14.3,
                    FwdPacketsPerSec = 13.44,
                    BwdPacketsPerSec = 0.29,
                    PacketLengthMean = 60.0,
                    PacketLengthStd = 2.4,
                    SynFlagCount = 184,
                    AckFlagCount = 4,
                    FinFlagCount = 0,
                    RstFlagCount = 180,
                    PshFlagCount = 0
                },
                FlowStatus = "Completed",
                Provenance = DataSourceProvenance.OfflinePcap,
                DatasetLabel = DatasetLabelProvenance.Suspicious,
                DatasetOrigin = fileName,
                IsDemoData = true
            },
            new()
            {
                Metadata = new FlowMetadata
                {
                    FlowId = "PCAP-9002",
                    SourceIp = "192.168.1.18",
                    DestinationIp = "172.217.16.14",
                    SourcePort = 51092,
                    DestinationPort = 443,
                    Protocol = "TCP",
                    FlowStartTime = now.AddMinutes(-12),
                    FlowEndTime = now.AddMinutes(-11).AddSeconds(-18)
                },
                Features = new FlowCalculatedFeatures
                {
                    FlowDurationSeconds = 41.62,
                    TotalFwdPackets = 62,
                    TotalBwdPackets = 88,
                    TotalLengthFwdBytes = 8_940,
                    TotalLengthBwdBytes = 92_410,
                    FlowBytesPerSec = 2435.13,
                    FlowPacketsPerSec = 3.60,
                    FlowIatMeanMs = 277.4,
                    FlowIatStdMs = 112.1,
                    FwdPacketsPerSec = 1.49,
                    BwdPacketsPerSec = 2.11,
                    PacketLengthMean = 675.6,
                    PacketLengthStd = 418.2,
                    SynFlagCount = 1,
                    AckFlagCount = 146,
                    FinFlagCount = 2,
                    RstFlagCount = 0,
                    PshFlagCount = 29
                },
                FlowStatus = "Completed",
                Provenance = DataSourceProvenance.OfflinePcap,
                DatasetLabel = DatasetLabelProvenance.Background,
                DatasetOrigin = fileName,
                IsDemoData = true
            },
            new()
            {
                Metadata = new FlowMetadata
                {
                    FlowId = "PCAP-9003",
                    SourceIp = "10.0.0.51",
                    DestinationIp = "8.8.8.8",
                    SourcePort = 57810,
                    DestinationPort = 53,
                    Protocol = "UDP",
                    FlowStartTime = now.AddMinutes(-11),
                    FlowEndTime = now.AddMinutes(-10).AddSeconds(-59)
                },
                Features = new FlowCalculatedFeatures
                {
                    FlowDurationSeconds = 0.24,
                    TotalFwdPackets = 2,
                    TotalBwdPackets = 2,
                    TotalLengthFwdBytes = 148,
                    TotalLengthBwdBytes = 312,
                    FlowBytesPerSec = 1916.67,
                    FlowPacketsPerSec = 16.67,
                    FlowIatMeanMs = 60.0,
                    FlowIatStdMs = 21.5,
                    FwdPacketsPerSec = 8.33,
                    BwdPacketsPerSec = 8.33,
                    PacketLengthMean = 115.0,
                    PacketLengthStd = 42.0,
                    SynFlagCount = 0,
                    AckFlagCount = 0,
                    FinFlagCount = 0,
                    RstFlagCount = 0,
                    PshFlagCount = 0
                },
                FlowStatus = "Completed",
                Provenance = DataSourceProvenance.OfflinePcap,
                DatasetLabel = DatasetLabelProvenance.Benign,
                DatasetOrigin = fileName,
                IsDemoData = true
            }
        };

        return new OfflinePcapAnalysisResult
        {
            FileName = fileName,
            FilePath = filePath,
            RunnerEngine = "offline_pcap_runner_v2.py (Demo Simulation)",
            ProcessedAt = now,
            DatasetProfile = "CTU-IDSEVAL-6 Schema (26 Columns: 8 Metadata + 18 Features)",
            PacketsRead = 19_482,
            PacketsProcessed = 19_410,
            PacketsIgnored = 72,
            CompletedFlows = 1_999,
            ProtocolEventsGenerated = 412,
            ProcessingErrors = 0,
            RuleAlertsTriggered = 1,
            SummaryReport = $"Offline PCAP run completed for '{fileName}'. Extracted 1,999 flows (18 ML features + 8 metadata fields). Existing Rules Engine triggered 1 POSSIBLE_PORT_SCAN alert from 192.168.1.45. Counts are strictly isolated from Live Monitoring totals.",
            IsDemoData = true,
            Flows = offlineFlows,
            ProtocolEvents =
            [
                "[TCP] SYN sweep detected across 142 destination ports from 192.168.1.45 -> 10.0.0.12 (RST ratio 97.8%)",
                "[DNS] Standard A/AAAA resolution to 8.8.8.8:53 (UDP, 240ms RTT)",
                "[TLS] Handshake completed 192.168.1.18 -> 172.217.16.14:443 (BACKGROUND traffic)"
            ]
        };
    }

    public List<SecurityAlert> GetAlerts(AlertQueryFilter? filter)
    {
        IEnumerable<SecurityAlert> query = _alerts;
        if (filter is not null)
        {
            if (filter.Severity.HasValue)
                query = query.Where(a => a.Severity == filter.Severity.Value);
            if (filter.Status.HasValue)
                query = query.Where(a => a.Status == filter.Status.Value);
            if (filter.SourceCategory.HasValue)
                query = query.Where(a => a.SourceCategory == filter.SourceCategory.Value);

            var cutoff = filter.TimeRange switch
            {
                "Last 1h" => DateTimeOffset.Now.AddHours(-1),
                "Last 6h" => DateTimeOffset.Now.AddHours(-6),
                "Last 24h" => DateTimeOffset.Now.AddHours(-24),
                "Last 7d" => DateTimeOffset.Now.AddDays(-7),
                _ => DateTimeOffset.MinValue
            };
            if (cutoff > DateTimeOffset.MinValue)
                query = query.Where(a => a.Timestamp >= cutoff);

            if (!string.IsNullOrWhiteSpace(filter.SearchText))
            {
                var term = filter.SearchText.Trim();
                query = query.Where(a =>
                    a.AlertId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.DetectionType.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.RuleOrModelName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.SourceIp.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.DestinationIp.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    a.RelatedFlowId.Contains(term, StringComparison.OrdinalIgnoreCase));
            }
        }

        return query.OrderByDescending(a => a.Timestamp).ToList();
    }

    public SecurityAlert? GetAlertById(string alertId) =>
        _alerts.FirstOrDefault(a => a.AlertId.Equals(alertId, StringComparison.OrdinalIgnoreCase));

    public AlertSeveritySummary GetAlertsSummary() => new()
    {
        CriticalCount = _alerts.Count(a => a.Severity == AlertSeverity.Critical),
        HighCount = _alerts.Count(a => a.Severity == AlertSeverity.High),
        MediumCount = _alerts.Count(a => a.Severity == AlertSeverity.Medium),
        LowCount = _alerts.Count(a => a.Severity == AlertSeverity.Low)
    };

    public bool UpdateAlertStatus(string alertId, AlertStatus newStatus)
    {
        var alert = GetAlertById(alertId);
        if (alert is null) return false;
        alert.Status = newStatus;
        return true;
    }

    public List<IncidentRecord> GetIncidents() => _incidents;

    public IncidentRecord? GetIncidentById(string incidentId) =>
        _incidents.FirstOrDefault(i => i.IncidentId.Equals(incidentId, StringComparison.OrdinalIgnoreCase));

    public AnalystNote AddIncidentNote(string incidentId, string content, string author)
    {
        var incident = GetIncidentById(incidentId) ?? _incidents.First();
        var note = new AnalystNote
        {
            NoteId = $"NOTE-{Random.Shared.Next(1000, 9999)}",
            Author = author,
            CreatedAt = DateTimeOffset.Now,
            Content = content
        };
        incident.Notes.Insert(0, note);
        incident.Timeline.Add(new IncidentTimelineEvent
        {
            Timestamp = note.CreatedAt,
            Title = "Analyst Note Added",
            Source = author,
            Description = content,
            Category = "Analyst"
        });
        return note;
    }

    public bool UpdateIncidentStatus(string incidentId, IncidentStatus newStatus)
    {
        var incident = GetIncidentById(incidentId);
        if (incident is null) return false;
        incident.Status = newStatus;
        if (newStatus == IncidentStatus.ConfirmedAttack)
            incident.VerificationState = VerificationState.Confirmed;
        incident.Timeline.Add(new IncidentTimelineEvent
        {
            Timestamp = DateTimeOffset.Now,
            Title = $"Incident Status Changed to {incident.StatusDisplay}",
            Source = "SOC Analyst Action",
            Description = $"Explicit analyst review updated incident status to {incident.StatusDisplay}.",
            Category = "Analyst"
        });
        return true;
    }

    public List<AiAnalysisResult> GetAiResults() => _aiResults;

    public AiAnalysisResult? GetAiResultById(string resultId) =>
        _aiResults.FirstOrDefault(r => r.ResultId.Equals(resultId, StringComparison.OrdinalIgnoreCase));

    public AiStatisticsSnapshot GetAiStatistics() => new()
    {
        TotalEvaluatedFlows = 148_210,
        SuspiciousPredictions = 15,
        NormalPredictions = 148_195,
        AverageConfidencePercent = 91.4,
        SupportedAttackClasses =
        [
            "DoS/DDoS",
            "Port Scan",
            "Brute Force",
            "Web Attacks",
            "Botnet",
            "Infiltration",
            "Unknown/Unusual Behavior"
        ],
        History =
        [
            new DetectionHistoryPoint { TimeLabel = "00:00", AiDetections = 12, RuleDetections = 9 },
            new DetectionHistoryPoint { TimeLabel = "04:00", AiDetections = 18, RuleDetections = 14 },
            new DetectionHistoryPoint { TimeLabel = "08:00", AiDetections = 31, RuleDetections = 24 },
            new DetectionHistoryPoint { TimeLabel = "12:00", AiDetections = 42, RuleDetections = 36 },
            new DetectionHistoryPoint { TimeLabel = "16:00", AiDetections = 37, RuleDetections = 29 },
            new DetectionHistoryPoint { TimeLabel = "20:00", AiDetections = 28, RuleDetections = 22 },
            new DetectionHistoryPoint { TimeLabel = "24:00", AiDetections = 34, RuleDetections = 27 }
        ],
        IsDemoData = true
    };

    public List<SiemEventRecord> GetSiemEvents(string? search, DetectionSourceCategory? source, AlertSeverity? severity)
    {
        IEnumerable<SiemEventRecord> q = _siemEvents;
        if (source.HasValue) q = q.Where(e => e.SourceCategory == source.Value);
        if (severity.HasValue) q = q.Where(e => e.Severity == severity.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            q = q.Where(e =>
                e.EventId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.EventType.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.SourceIp.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.DestinationIp.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                e.Summary.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (e.RelatedIncidentId?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        return q.OrderByDescending(e => e.Timestamp).ToList();
    }

    public List<SiemCorrelationGroup> GetSiemCorrelations() => _correlations;

    public SiemAnalyticsSnapshot GetSiemStatistics() => new()
    {
        SiemModuleStatus = ModuleOperationalStatus.Planned,
        IntegrationStatusMessage = "SIEM Backend is currently PLANNED. Displaying clearly labeled Demo / Mock event telemetry and correlation schema preview.",
        AlertsOverTime =
        [
            new AlertsOverTimePoint { TimeLabel = "00:00", AlertCount = 24 },
            new AlertsOverTimePoint { TimeLabel = "04:00", AlertCount = 38 },
            new AlertsOverTimePoint { TimeLabel = "08:00", AlertCount = 86 },
            new AlertsOverTimePoint { TimeLabel = "12:00", AlertCount = 114 },
            new AlertsOverTimePoint { TimeLabel = "16:00", AlertCount = 92 },
            new AlertsOverTimePoint { TimeLabel = "20:00", AlertCount = 74 },
            new AlertsOverTimePoint { TimeLabel = "24:00", AlertCount = 61 }
        ],
        SeverityDistribution = GetAlertsSummary(),
        DetectionTypes =
        [
            new DetectionTypeCount { Category = "Port Scan", Count = 32 },
            new DetectionTypeCount { Category = "DDoS", Count = 28 },
            new DetectionTypeCount { Category = "Brute Force", Count = 24 },
            new DetectionTypeCount { Category = "Web Attacks", Count = 18 },
            new DetectionTypeCount { Category = "Others", Count = 14 }
        ],
        TotalEventsIndexed = 48_920,
        CorrelatedIncidentsCount = _incidents.Count,
        IsDemoData = true
    };

    public List<GeneratedReportRecord> GetReports() => _reports;

    public GeneratedReportRecord GenerateReport(ReportGenerationRequest request)
    {
        var title = request.ReportType switch
        {
            ReportType.DailySecurityReport => $"Daily Security Report — {DateTime.Now:MMM dd, yyyy}",
            ReportType.WeeklySummary => $"Weekly SOC Summary — {request.DateRange}",
            ReportType.DetectionStatistics => $"Detection Engine Statistics — {DateTime.Now:MMM dd, yyyy}",
            ReportType.IncidentReport => $"Incident Investigation Report ({request.RelatedIncidentId ?? "#INC-2026-1147"})",
            _ => "SOC Security Report"
        };

        var report = new GeneratedReportRecord
        {
            ReportId = $"RPT-{DateTime.Now:yyyyMMdd}-{Random.Shared.Next(100, 999)}",
            Title = title,
            ReportType = request.ReportType,
            Format = request.Format,
            GeneratedAt = DateTimeOffset.Now,
            DateRange = request.DateRange,
            Summary = $"Generated from Demo / Mock telemetry ({_alerts.Count} alerts, {_incidents.Count} incidents, 4 operational rules + AI comparison).",
            IsDemoData = true
        };
        _reports.Insert(0, report);
        return report;
    }

    private static List<NetworkFlowRecord> BuildMockFlows(DateTimeOffset now) =>
    [
        new()
        {
            Metadata = new FlowMetadata
            {
                FlowId = "F-10472", SourceIp = "192.168.1.45", DestinationIp = "10.0.0.1",
                SourcePort = 51432, DestinationPort = 22, Protocol = "TCP",
                FlowStartTime = now.AddMinutes(-8), FlowEndTime = null
            },
            Features = new FlowCalculatedFeatures
            {
                FlowDurationSeconds = 12.30, TotalFwdPackets = 214, TotalBwdPackets = 12,
                TotalLengthFwdBytes = 14_980, TotalLengthBwdBytes = 1_440,
                FlowBytesPerSec = 1_334.96, FlowPacketsPerSec = 18.37,
                FlowIatMeanMs = 54.4, FlowIatStdMs = 11.2,
                FwdPacketsPerSec = 17.40, BwdPacketsPerSec = 0.98,
                PacketLengthMean = 72.7, PacketLengthStd = 18.5,
                SynFlagCount = 198, AckFlagCount = 14, FinFlagCount = 0, RstFlagCount = 184, PshFlagCount = 2
            },
            FlowStatus = "Active", Provenance = DataSourceProvenance.DemoMock,
            DatasetLabel = DatasetLabelProvenance.Suspicious, DatasetOrigin = "CTU-IDSEVAL-6 PortScan_1 (Mock)", IsDemoData = true
        },
        new()
        {
            Metadata = new FlowMetadata
            {
                FlowId = "F-10473", SourceIp = "10.0.0.23", DestinationIp = "172.16.0.10",
                SourcePort = 44180, DestinationPort = 80, Protocol = "TCP",
                FlowStartTime = now.AddMinutes(-10), FlowEndTime = null
            },
            Features = new FlowCalculatedFeatures
            {
                FlowDurationSeconds = 10.70, TotalFwdPackets = 18_420, TotalBwdPackets = 240,
                TotalLengthFwdBytes = 2_486_700, TotalLengthBwdBytes = 18_240,
                FlowBytesPerSec = 234_106.54, FlowPacketsPerSec = 1_743.93,
                FlowIatMeanMs = 0.57, FlowIatStdMs = 0.22,
                FwdPacketsPerSec = 1_721.50, BwdPacketsPerSec = 22.43,
                PacketLengthMean = 134.2, PacketLengthStd = 41.8,
                SynFlagCount = 4_812, AckFlagCount = 910, FinFlagCount = 12, RstFlagCount = 614, PshFlagCount = 120
            },
            FlowStatus = "Active", Provenance = DataSourceProvenance.DemoMock,
            DatasetLabel = DatasetLabelProvenance.Suspicious, DatasetOrigin = "Simulated High-Rate Burst", IsDemoData = true
        },
        new()
        {
            Metadata = new FlowMetadata
            {
                FlowId = "F-10474", SourceIp = "192.168.1.10", DestinationIp = "8.8.8.8",
                SourcePort = 56104, DestinationPort = 53, Protocol = "UDP",
                FlowStartTime = now.AddMinutes(-14), FlowEndTime = now.AddMinutes(-13).AddSeconds(-48)
            },
            Features = new FlowCalculatedFeatures
            {
                FlowDurationSeconds = 1.42, TotalFwdPackets = 12, TotalBwdPackets = 12,
                TotalLengthFwdBytes = 1_080, TotalLengthBwdBytes = 2_840,
                FlowBytesPerSec = 2_760.56, FlowPacketsPerSec = 16.90,
                FlowIatMeanMs = 59.1, FlowIatStdMs = 18.4,
                FwdPacketsPerSec = 8.45, BwdPacketsPerSec = 8.45,
                PacketLengthMean = 163.3, PacketLengthStd = 74.1,
                SynFlagCount = 0, AckFlagCount = 0, FinFlagCount = 0, RstFlagCount = 0, PshFlagCount = 0
            },
            FlowStatus = "Completed", Provenance = DataSourceProvenance.DemoMock,
            DatasetLabel = DatasetLabelProvenance.Benign, DatasetOrigin = "CTU Benign Profile (Mock)", IsDemoData = true
        },
        new()
        {
            Metadata = new FlowMetadata
            {
                FlowId = "F-10475", SourceIp = "172.16.0.12", DestinationIp = "192.168.1.9",
                SourcePort = 49318, DestinationPort = 445, Protocol = "TCP",
                FlowStartTime = now.AddMinutes(-18), FlowEndTime = null
            },
            Features = new FlowCalculatedFeatures
            {
                FlowDurationSeconds = 28.90, TotalFwdPackets = 640, TotalBwdPackets = 590,
                TotalLengthFwdBytes = 4_820_000, TotalLengthBwdBytes = 92_400,
                FlowBytesPerSec = 170_013.84, FlowPacketsPerSec = 42.56,
                FlowIatMeanMs = 23.5, FlowIatStdMs = 9.8,
                FwdPacketsPerSec = 22.15, BwdPacketsPerSec = 20.42,
                PacketLengthMean = 3_993.8, PacketLengthStd = 1_420.5,
                SynFlagCount = 2, AckFlagCount = 1_210, FinFlagCount = 0, RstFlagCount = 0, PshFlagCount = 412
            },
            FlowStatus = "Active", Provenance = DataSourceProvenance.DemoMock,
            DatasetLabel = DatasetLabelProvenance.UnknownUnverified, DatasetOrigin = "Internal Segment Telemetry (Mock)", IsDemoData = true
        },
        new()
        {
            Metadata = new FlowMetadata
            {
                FlowId = "F-10476", SourceIp = "192.168.1.78", DestinationIp = "10.0.0.5",
                SourcePort = 39812, DestinationPort = 22, Protocol = "TCP",
                FlowStartTime = now.AddMinutes(-24), FlowEndTime = now.AddMinutes(-22)
            },
            Features = new FlowCalculatedFeatures
            {
                FlowDurationSeconds = 118.40, TotalFwdPackets = 980, TotalBwdPackets = 964,
                TotalLengthFwdBytes = 148_200, TotalLengthBwdBytes = 214_600,
                FlowBytesPerSec = 3_064.19, FlowPacketsPerSec = 16.42,
                FlowIatMeanMs = 60.9, FlowIatStdMs = 15.2,
                FwdPacketsPerSec = 8.28, BwdPacketsPerSec = 8.14,
                PacketLengthMean = 186.6, PacketLengthStd = 62.4,
                SynFlagCount = 42, AckFlagCount = 1_890, FinFlagCount = 38, RstFlagCount = 4, PshFlagCount = 540
            },
            FlowStatus = "Completed", Provenance = DataSourceProvenance.DemoMock,
            DatasetLabel = DatasetLabelProvenance.Suspicious, DatasetOrigin = "SSH Auth Burst (Mock)", IsDemoData = true
        },
        new()
        {
            Metadata = new FlowMetadata
            {
                FlowId = "F-10477", SourceIp = "192.168.1.22", DestinationIp = "93.184.216.34",
                SourcePort = 52890, DestinationPort = 443, Protocol = "TCP",
                FlowStartTime = now.AddMinutes(-27), FlowEndTime = now.AddMinutes(-26).AddSeconds(-50)
            },
            Features = new FlowCalculatedFeatures
            {
                FlowDurationSeconds = 9.40, TotalFwdPackets = 38, TotalBwdPackets = 38,
                TotalLengthFwdBytes = 4_920, TotalLengthBwdBytes = 11_260,
                FlowBytesPerSec = 1_721.28, FlowPacketsPerSec = 8.09,
                FlowIatMeanMs = 123.6, FlowIatStdMs = 45.1,
                FwdPacketsPerSec = 4.04, BwdPacketsPerSec = 4.04,
                PacketLengthMean = 212.9, PacketLengthStd = 148.0,
                SynFlagCount = 1, AckFlagCount = 74, FinFlagCount = 2, RstFlagCount = 0, PshFlagCount = 18
            },
            FlowStatus = "Completed", Provenance = DataSourceProvenance.DemoMock,
            DatasetLabel = DatasetLabelProvenance.Background, DatasetOrigin = "CTU Background Traffic (Mock)", IsDemoData = true
        },
        new()
        {
            Metadata = new FlowMetadata
            {
                FlowId = "F-10478", SourceIp = "10.0.0.45", DestinationIp = "10.0.0.254",
                SourcePort = 0, DestinationPort = 0, Protocol = "ICMP",
                FlowStartTime = now.AddMinutes(-31), FlowEndTime = now.AddMinutes(-30).AddSeconds(-52)
            },
            Features = new FlowCalculatedFeatures
            {
                FlowDurationSeconds = 8.10, TotalFwdPackets = 64, TotalBwdPackets = 64,
                TotalLengthFwdBytes = 4_096, TotalLengthBwdBytes = 4_096,
                FlowBytesPerSec = 1_011.36, FlowPacketsPerSec = 15.80,
                FlowIatMeanMs = 63.2, FlowIatStdMs = 3.1,
                FwdPacketsPerSec = 7.90, BwdPacketsPerSec = 7.90,
                PacketLengthMean = 64.0, PacketLengthStd = 0.0,
                SynFlagCount = 0, AckFlagCount = 0, FinFlagCount = 0, RstFlagCount = 0, PshFlagCount = 0
            },
            FlowStatus = "Completed", Provenance = DataSourceProvenance.DemoMock,
            DatasetLabel = DatasetLabelProvenance.Background, DatasetOrigin = "Subnet Ping Sweep Check (Mock)", IsDemoData = true
        },
        new()
        {
            Metadata = new FlowMetadata
            {
                FlowId = "F-10479", SourceIp = "192.168.1.105", DestinationIp = "172.16.0.25",
                SourcePort = 61022, DestinationPort = 8080, Protocol = "TCP",
                FlowStartTime = now.AddMinutes(-36), FlowEndTime = null
            },
            Features = new FlowCalculatedFeatures
            {
                FlowDurationSeconds = 44.20, TotalFwdPackets = 510, TotalBwdPackets = 488,
                TotalLengthFwdBytes = 642_100, TotalLengthBwdBytes = 128_900,
                FlowBytesPerSec = 17_443.44, FlowPacketsPerSec = 22.58,
                FlowIatMeanMs = 44.3, FlowIatStdMs = 19.7,
                FwdPacketsPerSec = 11.54, BwdPacketsPerSec = 11.04,
                PacketLengthMean = 772.5, PacketLengthStd = 389.4,
                SynFlagCount = 3, AckFlagCount = 990, FinFlagCount = 1, RstFlagCount = 0, PshFlagCount = 310
            },
            FlowStatus = "Active", Provenance = DataSourceProvenance.DemoMock,
            DatasetLabel = DatasetLabelProvenance.UnknownUnverified, DatasetOrigin = "HTTP API Gateway (Mock)", IsDemoData = true
        }
    ];

    private static List<SecurityAlert> BuildMockAlerts(DateTimeOffset now) =>
    [
        new()
        {
            AlertId = "ALT-2026-0891", Timestamp = now.AddMinutes(-2), Severity = AlertSeverity.Critical,
            DetectionType = "POSSIBLE_PORT_SCAN", RuleOrModelName = "Existing Rules Engine :: POSSIBLE_PORT_SCAN",
            SourceCategory = DetectionSourceCategory.ExistingRulesEngine, SourceComponentDisplay = "Existing Rules Engine",
            SourceIp = "192.168.1.45", DestinationIp = "10.0.0.1", SourcePort = 51432, DestinationPort = 22, Protocol = "TCP",
            RelatedFlowId = "F-10472", RelatedIncidentId = "#INC-2026-1147",
            Explanation = "Source 192.168.1.45 initiated 198 TCP SYN probes across sequential destination ports with 184 RST responses within 12.3 seconds.",
            EvidenceSummary = "SynFlagCount=198, RstFlagCount=184, FlowPacketsPerSec=18.37, UniqueDstPorts=142 (matches CTU PortScan pattern).",
            VerificationState = VerificationState.SuspiciousReviewNeeded,
            DatasetLabel = DatasetLabelProvenance.Suspicious, Status = AlertStatus.New, IsDemoData = true
        },
        new()
        {
            AlertId = "ALT-2026-0890", Timestamp = now.AddMinutes(-5), Severity = AlertSeverity.High,
            DetectionType = "HIGH_PACKET_RATE", RuleOrModelName = "Existing Rules Engine :: HIGH_PACKET_RATE",
            SourceCategory = DetectionSourceCategory.ExistingRulesEngine, SourceComponentDisplay = "Existing Rules Engine",
            SourceIp = "10.0.0.23", DestinationIp = "172.16.0.10", SourcePort = 44180, DestinationPort = 80, Protocol = "TCP",
            RelatedFlowId = "F-10473", RelatedIncidentId = "#INC-2026-1148",
            Explanation = "Flow packet rate reached 1,743.93 packets/s exceeding configured HIGH_PACKET_RATE threshold (1,000 pkt/s).",
            EvidenceSummary = "TotalFwdPackets=18,420, FlowDuration=10.70s, SynFlagCount=4,812.",
            VerificationState = VerificationState.SuspiciousReviewNeeded,
            DatasetLabel = DatasetLabelProvenance.Suspicious, Status = AlertStatus.Investigating, IsDemoData = true
        },
        new()
        {
            AlertId = "ALT-2026-0889", Timestamp = now.AddMinutes(-9), Severity = AlertSeverity.High,
            DetectionType = "SYN_ACTIVITY", RuleOrModelName = "Existing Rules Engine :: SYN_ACTIVITY",
            SourceCategory = DetectionSourceCategory.ExistingRulesEngine, SourceComponentDisplay = "Existing Rules Engine",
            SourceIp = "10.0.0.23", DestinationIp = "172.16.0.10", SourcePort = 44180, DestinationPort = 80, Protocol = "TCP",
            RelatedFlowId = "F-10473", RelatedIncidentId = "#INC-2026-1148",
            Explanation = "Elevated half-open SYN burst observed with low ACK completion ratio.",
            EvidenceSummary = "SynFlagCount=4,812 vs AckFlagCount=910.",
            VerificationState = VerificationState.SuspiciousReviewNeeded,
            DatasetLabel = DatasetLabelProvenance.Suspicious, Status = AlertStatus.Investigating, IsDemoData = true
        },
        new()
        {
            AlertId = "ALT-2026-0888", Timestamp = now.AddMinutes(-14), Severity = AlertSeverity.Medium,
            DetectionType = "HIGH_BYTE_RATE", RuleOrModelName = "Existing Rules Engine :: HIGH_BYTE_RATE",
            SourceCategory = DetectionSourceCategory.ExistingRulesEngine, SourceComponentDisplay = "Existing Rules Engine",
            SourceIp = "172.16.0.12", DestinationIp = "192.168.1.9", SourcePort = 49318, DestinationPort = 445, Protocol = "TCP",
            RelatedFlowId = "F-10475", RelatedIncidentId = "#INC-2026-1149",
            Explanation = "Sustained outbound SMB payload transfer averaged 170.0 KB/s across 28.9s.",
            EvidenceSummary = "TotalLengthFwdBytes=4,820,000, FlowBytesPerSec=170,013.84.",
            VerificationState = VerificationState.Unverified,
            DatasetLabel = DatasetLabelProvenance.UnknownUnverified, Status = AlertStatus.New, IsDemoData = true
        },
        new()
        {
            AlertId = "ALT-2026-0887", Timestamp = now.AddMinutes(-19), Severity = AlertSeverity.Critical,
            DetectionType = "Port Scan (AI Model)", RuleOrModelName = "AI Classifier v2.4 :: Port Scan",
            SourceCategory = DetectionSourceCategory.AiDetection, SourceComponentDisplay = "AI Detection",
            SourceIp = "192.168.1.45", DestinationIp = "10.0.0.1", SourcePort = 51432, DestinationPort = 22, Protocol = "TCP",
            RelatedFlowId = "F-10472", RelatedIncidentId = "#INC-2026-1147",
            Explanation = "AI inference flagged flow F-10472 as Suspicious (Class: Port Scan). Corroborates Existing Rules Engine alert ALT-2026-0891.",
            EvidenceSummary = "AnomalyScore=0.93 | ModelConfidence=95.7% (displayed separately from Alert Severity).",
            VerificationState = VerificationState.SuspiciousReviewNeeded,
            DatasetLabel = DatasetLabelProvenance.Suspicious, Status = AlertStatus.Investigating, IsDemoData = true
        },
        new()
        {
            AlertId = "ALT-2026-0886", Timestamp = now.AddMinutes(-26), Severity = AlertSeverity.Medium,
            DetectionType = "Brute Force (SSH Pattern)", RuleOrModelName = "AI Classifier v2.4 :: Brute Force",
            SourceCategory = DetectionSourceCategory.AiDetection, SourceComponentDisplay = "AI Detection",
            SourceIp = "192.168.1.78", DestinationIp = "10.0.0.5", SourcePort = 39812, DestinationPort = 22, Protocol = "TCP",
            RelatedFlowId = "F-10476", RelatedIncidentId = "#INC-2026-1149",
            Explanation = "Repeated short-interval SSH authentication cycles detected over 118.4s.",
            EvidenceSummary = "SynFlagCount=42, FinFlagCount=38, FlowIatMeanMs=60.9.",
            VerificationState = VerificationState.Confirmed,
            DatasetLabel = DatasetLabelProvenance.MaliciousConfirmed, Status = AlertStatus.Resolved, IsDemoData = true
        },
        new()
        {
            AlertId = "ALT-2026-0885", Timestamp = now.AddMinutes(-33), Severity = AlertSeverity.Low,
            DetectionType = "Unusual ICMP Sweep", RuleOrModelName = "SIEM Correlation (Planned Preview)",
            SourceCategory = DetectionSourceCategory.SiemCorrelation, SourceComponentDisplay = "SIEM Correlation (Demo)",
            SourceIp = "10.0.0.45", DestinationIp = "10.0.0.254", SourcePort = 0, DestinationPort = 0, Protocol = "ICMP",
            RelatedFlowId = "F-10478", RelatedIncidentId = null,
            Explanation = "Periodic ICMP echo sequence observed; kept as unverified background telemetry until analyst review.",
            EvidenceSummary = "TotalFwdPackets=64, PacketLengthMean=64.0.",
            VerificationState = VerificationState.Unverified,
            DatasetLabel = DatasetLabelProvenance.Background, Status = AlertStatus.FalsePositive, IsDemoData = true
        },
        new()
        {
            AlertId = "ALT-2026-0884", Timestamp = now.AddMinutes(-41), Severity = AlertSeverity.Low,
            DetectionType = "Web Attacks (HTTP Anomaly)", RuleOrModelName = "AI Classifier v2.4 :: Web Attacks",
            SourceCategory = DetectionSourceCategory.AiDetection, SourceComponentDisplay = "AI Detection",
            SourceIp = "192.168.1.105", DestinationIp = "172.16.0.25", SourcePort = 61022, DestinationPort = 8080, Protocol = "TCP",
            RelatedFlowId = "F-10479", RelatedIncidentId = null,
            Explanation = null, // Deliberately null to demonstrate "Not Available" data integrity handling
            EvidenceSummary = "FlowBytesPerSec=17,443.44, PshFlagCount=310.",
            VerificationState = VerificationState.Unverified,
            DatasetLabel = DatasetLabelProvenance.UnknownUnverified, Status = AlertStatus.New, IsDemoData = true
        }
    ];

    private static List<AiAnalysisResult> BuildMockAiResults(DateTimeOffset now) =>
    [
        new()
        {
            ResultId = "AI-RES-501", FlowId = "F-10472", SourceIp = "192.168.1.45", DestinationIp = "10.0.0.1",
            IsSuspicious = true, PredictedClass = "Port Scan",
            AnomalyScore = 0.93, ModelConfidencePercent = 95.7,
            ModelVersion = "soc-rf-xgb-ensemble-v2.4", PredictionTimestamp = now.AddMinutes(-2),
            Explanation = "Multiple TCP SYN connection attempts to distinct destination ports within a 12.3s window with abnormally high RST ratio.",
            IsDemoData = true,
            TopFeatures =
            [
                new FeatureContributionItem { FeatureName = "Flow Duration", NormalizedImportance = 0.87, ObservedValue = "12.30 s" },
                new FeatureContributionItem { FeatureName = "Packets/s", NormalizedImportance = 0.72, ObservedValue = "18.37 pkt/s" },
                new FeatureContributionItem { FeatureName = "Bytes/s", NormalizedImportance = 0.64, ObservedValue = "1,334.96 B/s" },
                new FeatureContributionItem { FeatureName = "SYN Count", NormalizedImportance = 0.91, ObservedValue = "198 flags" },
                new FeatureContributionItem { FeatureName = "Unique Ports", NormalizedImportance = 0.84, ObservedValue = "142 ports" },
                new FeatureContributionItem { FeatureName = "Flow IAT Mean", NormalizedImportance = 0.58, ObservedValue = "54.4 ms" }
            ],
            RulesComparison = new AiVsRulesComparison
            {
                FlowId = "F-10472",
                ExistingRulesResult = "Triggered: POSSIBLE_PORT_SCAN",
                ExistingRulesTriggered = true,
                AnomalyRulesStatus = "In Progress (anomaly_rules_engine.py — Not Operational)",
                AiModelResult = "Suspicious :: Port Scan (Conf 95.7% | Anomaly 0.93)",
                AiModelFlagged = true,
                Agreement = AiAgreementState.Agreement,
                SupportingEvidence = "Both Existing Rules Engine and AI Model independently flagged horizontal/vertical SYN probing on 192.168.1.45."
            }
        },
        new()
        {
            ResultId = "AI-RES-502", FlowId = "F-10473", SourceIp = "10.0.0.23", DestinationIp = "172.16.0.10",
            IsSuspicious = true, PredictedClass = "DoS/DDoS",
            AnomalyScore = 0.89, ModelConfidencePercent = 91.2,
            ModelVersion = "soc-rf-xgb-ensemble-v2.4", PredictionTimestamp = now.AddMinutes(-5),
            Explanation = "Extreme forward packet velocity (1,721.5 pkt/s) and sub-millisecond inter-arrival time consistent with SYN flood / DoS burst.",
            IsDemoData = true,
            TopFeatures =
            [
                new FeatureContributionItem { FeatureName = "Packets/s", NormalizedImportance = 0.96, ObservedValue = "1,743.93 pkt/s" },
                new FeatureContributionItem { FeatureName = "SYN Count", NormalizedImportance = 0.88, ObservedValue = "4,812 flags" },
                new FeatureContributionItem { FeatureName = "Bytes/s", NormalizedImportance = 0.81, ObservedValue = "234.1 KB/s" },
                new FeatureContributionItem { FeatureName = "Flow IAT Mean", NormalizedImportance = 0.77, ObservedValue = "0.57 ms" },
                new FeatureContributionItem { FeatureName = "Flow Duration", NormalizedImportance = 0.45, ObservedValue = "10.70 s" },
                new FeatureContributionItem { FeatureName = "Packet Length Mean", NormalizedImportance = 0.39, ObservedValue = "134.2 B" }
            ],
            RulesComparison = new AiVsRulesComparison
            {
                FlowId = "F-10473",
                ExistingRulesResult = "Triggered: HIGH_PACKET_RATE + SYN_ACTIVITY",
                ExistingRulesTriggered = true,
                AnomalyRulesStatus = "In Progress (anomaly_rules_engine.py — Not Operational)",
                AiModelResult = "Suspicious :: DoS/DDoS (Conf 91.2% | Anomaly 0.89)",
                AiModelFlagged = true,
                Agreement = AiAgreementState.Agreement,
                SupportingEvidence = "High packet velocity and SYN flooding corroborated across Rules Engine and AI backend."
            }
        },
        new()
        {
            ResultId = "AI-RES-503", FlowId = "F-10476", SourceIp = "192.168.1.78", DestinationIp = "10.0.0.5",
            IsSuspicious = true, PredictedClass = "Brute Force",
            AnomalyScore = 0.78, ModelConfidencePercent = 88.4,
            ModelVersion = "soc-rf-xgb-ensemble-v2.4", PredictionTimestamp = now.AddMinutes(-26),
            Explanation = "Repetitive SSH handshake teardown cadence (42 SYN / 38 FIN) with regular 60.9ms IAT suggests automated credential testing.",
            IsDemoData = true,
            TopFeatures =
            [
                new FeatureContributionItem { FeatureName = "Flow Duration", NormalizedImportance = 0.79, ObservedValue = "118.40 s" },
                new FeatureContributionItem { FeatureName = "Flow IAT Mean", NormalizedImportance = 0.74, ObservedValue = "60.9 ms" },
                new FeatureContributionItem { FeatureName = "SYN Count", NormalizedImportance = 0.65, ObservedValue = "42 flags" },
                new FeatureContributionItem { FeatureName = "Packets/s", NormalizedImportance = 0.52, ObservedValue = "16.42 pkt/s" },
                new FeatureContributionItem { FeatureName = "Bytes/s", NormalizedImportance = 0.41, ObservedValue = "3,064.19 B/s" },
                new FeatureContributionItem { FeatureName = "Unique Ports", NormalizedImportance = 0.18, ObservedValue = "1 port (22)" }
            ],
            RulesComparison = new AiVsRulesComparison
            {
                FlowId = "F-10476",
                ExistingRulesResult = "No Rule Triggered (below packet/byte rate thresholds)",
                ExistingRulesTriggered = false,
                AnomalyRulesStatus = "In Progress (anomaly_rules_engine.py — Not Operational)",
                AiModelResult = "Suspicious :: Brute Force (Conf 88.4% | Anomaly 0.78)",
                AiModelFlagged = true,
                Agreement = AiAgreementState.Disagreement,
                SupportingEvidence = "Low-and-slow SSH credential stuffing stayed beneath static rate rules; AI model caught behavioral cadence."
            }
        },
        new()
        {
            ResultId = "AI-RES-504", FlowId = "F-10479", SourceIp = "192.168.1.105", DestinationIp = "172.16.0.25",
            IsSuspicious = true, PredictedClass = "Unknown/Unusual Behavior",
            AnomalyScore = 0.71, ModelConfidencePercent = null, // Null -> displays "Not Available"
            ModelVersion = "soc-iso-forest-preview-v0.9", PredictionTimestamp = now.AddMinutes(-41),
            Explanation = null, // Null -> displays "Not Available"
            IsDemoData = true,
            TopFeatures =
            [
                new FeatureContributionItem { FeatureName = "Bytes/s", NormalizedImportance = 0.68, ObservedValue = "17.4 KB/s" },
                new FeatureContributionItem { FeatureName = "Flow Duration", NormalizedImportance = 0.59, ObservedValue = "44.20 s" },
                new FeatureContributionItem { FeatureName = "Packets/s", NormalizedImportance = 0.48, ObservedValue = "22.58 pkt/s" },
                new FeatureContributionItem { FeatureName = "Flow IAT Mean", NormalizedImportance = 0.44, ObservedValue = "44.3 ms" },
                new FeatureContributionItem { FeatureName = "SYN Count", NormalizedImportance = 0.14, ObservedValue = "3 flags" },
                new FeatureContributionItem { FeatureName = "Unique Ports", NormalizedImportance = 0.12, ObservedValue = "1 port (8080)" }
            ],
            RulesComparison = new AiVsRulesComparison
            {
                FlowId = "F-10479",
                ExistingRulesResult = "No Rule Triggered",
                ExistingRulesTriggered = false,
                AnomalyRulesStatus = "In Progress (anomaly_rules_engine.py — Not Operational)",
                AiModelResult = "Suspicious :: Unknown/Unusual Behavior (Confidence: Not Available)",
                AiModelFlagged = true,
                Agreement = AiAgreementState.Disagreement,
                SupportingEvidence = null
            }
        },
        new()
        {
            ResultId = "AI-RES-505", FlowId = "F-10474", SourceIp = "192.168.1.10", DestinationIp = "8.8.8.8",
            IsSuspicious = false, PredictedClass = "Normal",
            AnomalyScore = 0.08, ModelConfidencePercent = 98.9,
            ModelVersion = "soc-rf-xgb-ensemble-v2.4", PredictionTimestamp = now.AddMinutes(-14),
            Explanation = "Standard symmetric DNS UDP query/response profile aligned with benign baseline.",
            IsDemoData = true,
            TopFeatures =
            [
                new FeatureContributionItem { FeatureName = "Flow Duration", NormalizedImportance = 0.12, ObservedValue = "1.42 s" },
                new FeatureContributionItem { FeatureName = "Packets/s", NormalizedImportance = 0.15, ObservedValue = "16.90 pkt/s" },
                new FeatureContributionItem { FeatureName = "Bytes/s", NormalizedImportance = 0.11, ObservedValue = "2,760.56 B/s" },
                new FeatureContributionItem { FeatureName = "SYN Count", NormalizedImportance = 0.00, ObservedValue = "0 flags" },
                new FeatureContributionItem { FeatureName = "Unique Ports", NormalizedImportance = 0.05, ObservedValue = "1 port (53)" },
                new FeatureContributionItem { FeatureName = "Flow IAT Mean", NormalizedImportance = 0.09, ObservedValue = "59.1 ms" }
            ],
            RulesComparison = new AiVsRulesComparison
            {
                FlowId = "F-10474",
                ExistingRulesResult = "No Rule Triggered (Normal)",
                ExistingRulesTriggered = false,
                AnomalyRulesStatus = "In Progress (anomaly_rules_engine.py — Not Operational)",
                AiModelResult = "Normal (Conf 98.9% | Anomaly 0.08)",
                AiModelFlagged = false,
                Agreement = AiAgreementState.Agreement,
                SupportingEvidence = "Both Existing Rules Engine and AI backend classify DNS flow as normal."
            }
        }
    ];

    private static List<IncidentRecord> BuildMockIncidents(DateTimeOffset now, List<SecurityAlert> alerts, List<NetworkFlowRecord> flows) =>
    [
        new()
        {
            IncidentId = "#INC-2026-1147",
            Title = "Possible Horizontal Port Scan from Internal Host 192.168.1.45",
            Summary = "Possible Port Scan activity detected from 192.168.1.45 targeting multiple destination ports on 10.0.0.1. Corroborated by Existing Rules Engine (POSSIBLE_PORT_SCAN) and AI Detection backend. Pending explicit analyst verification before marking as Confirmed Attack.",
            Severity = AlertSeverity.Critical,
            Status = IncidentStatus.Investigating,
            DetectedBy = "Existing Rules Engine + AI Detection",
            AffectedHosts = ["192.168.1.45 (Source)", "10.0.0.1 (Target Gateway)"],
            FirstSeen = now.AddMinutes(-8),
            LastSeen = now.AddMinutes(-2),
            AiConfidencePercent = 95.7,
            AiAnomalyScore = 0.93,
            VerificationState = VerificationState.SuspiciousReviewNeeded,
            IsDemoData = true,
            RelatedAlerts = alerts.Where(a => a.RelatedIncidentId == "#INC-2026-1147").ToList(),
            RelatedFlows = flows.Where(f => f.FlowId is "F-10472" or "F-10474").ToList(),
            Timeline =
            [
                new IncidentTimelineEvent
                {
                    Timestamp = now.AddMinutes(-8),
                    Title = "Initial Network Flow Anomaly Observed",
                    Source = "Flow Processing (flow_engine_v2.py)",
                    Description = "Flow F-10472 opened from 192.168.1.45:51432 -> 10.0.0.1:22 with rapidly climbing TCP SYN count.",
                    Category = "Network"
                },
                new IncidentTimelineEvent
                {
                    Timestamp = now.AddMinutes(-5),
                    Title = "Rule Triggered: POSSIBLE_PORT_SCAN",
                    Source = "Existing Rules Engine",
                    Description = "Alert ALT-2026-0891 generated after 198 SYN packets and 184 RST responses across 142 ports.",
                    Category = "Rule"
                },
                new IncidentTimelineEvent
                {
                    Timestamp = now.AddMinutes(-3),
                    Title = "AI Analysis: Suspicious (Port Scan)",
                    Source = "AI Detection Backend (v2.4)",
                    Description = "Model classified flow F-10472 as Port Scan (Confidence: 95.7%, Anomaly Score: 0.93).",
                    Category = "AI"
                },
                new IncidentTimelineEvent
                {
                    Timestamp = now.AddMinutes(-2),
                    Title = "Correlation: Incident #INC-2026-1147 Created",
                    Source = "SOC Correlation Engine (Demo)",
                    Description = "Grouped 2 alerts and 2 network flows into an investigation queue item (Unconfirmed — awaiting analyst review).",
                    Category = "Correlation"
                }
            ],
            EvidenceItems =
            [
                new IncidentEvidenceItem
                {
                    EvidenceId = "EVD-401",
                    Title = "TCP SYN/RST Flag Ratio Anomaly (Flow F-10472)",
                    SourceComponent = "Existing Rules Engine (POSSIBLE_PORT_SCAN)",
                    ProtocolInfo = "TCP | 192.168.1.45:51432 -> 10.0.0.1:22",
                    CapturedAt = now.AddMinutes(-5),
                    Explanation = "198 SYN packets with only 14 ACK packets and 184 RST packets strongly indicates automated port discovery.",
                    RawFeaturesSummary = "FlowDuration=12.30s | FwdPkts=214 | BwdPkts=12 | FlowPkts/s=18.37 | FlowBytes/s=1334.96 | IAT_Mean=54.4ms | SYN=198 | RST=184"
                },
                new IncidentEvidenceItem
                {
                    EvidenceId = "EVD-402",
                    Title = "AI Feature Attribution Breakdown (AI-RES-501)",
                    SourceComponent = "AI Detection Backend (soc-rf-xgb-ensemble-v2.4)",
                    ProtocolInfo = "TCP | Flow F-10472",
                    CapturedAt = now.AddMinutes(-3),
                    Explanation = "Top contributing features: SYN Count (0.91), Flow Duration (0.87), Unique Ports (0.84), Packets/s (0.72).",
                    RawFeaturesSummary = "Binary=Suspicious | PredictedClass=Port Scan | AnomalyScore=0.93 | ModelConfidence=95.7%"
                }
            ],
            Notes =
            [
                new AnalystNote
                {
                    NoteId = "NOTE-1024",
                    Author = "Alex Mercer (SOC Tier-2)",
                    CreatedAt = now.AddMinutes(-1),
                    Content = "Checking asset inventory for 192.168.1.45 to verify whether an authorized vulnerability scan was scheduled before confirming incident."
                }
            ]
        },
        new()
        {
            IncidentId = "#INC-2026-1148",
            Title = "High-Rate TCP SYN Burst Targeting Web Server 172.16.0.10",
            Summary = "Triggered HIGH_PACKET_RATE and SYN_ACTIVITY rules alongside AI DoS/DDoS classification on flow F-10473.",
            Severity = AlertSeverity.High,
            Status = IncidentStatus.Investigating,
            DetectedBy = "Existing Rules Engine + AI Detection",
            AffectedHosts = ["10.0.0.23 (Source)", "172.16.0.10 (Web Host :80)"],
            FirstSeen = now.AddMinutes(-10),
            LastSeen = now.AddMinutes(-4),
            AiConfidencePercent = 91.2,
            AiAnomalyScore = 0.89,
            VerificationState = VerificationState.SuspiciousReviewNeeded,
            IsDemoData = true,
            RelatedAlerts = alerts.Where(a => a.RelatedIncidentId == "#INC-2026-1148").ToList(),
            RelatedFlows = flows.Where(f => f.FlowId == "F-10473").ToList(),
            Timeline =
            [
                new IncidentTimelineEvent
                {
                    Timestamp = now.AddMinutes(-10),
                    Title = "Traffic Spike Detected on Port 80",
                    Source = "Flow Processing",
                    Description = "Forward packet rate exceeded 1,700 pkt/s on flow F-10473.",
                    Category = "Network"
                },
                new IncidentTimelineEvent
                {
                    Timestamp = now.AddMinutes(-5),
                    Title = "Rules Triggered: HIGH_PACKET_RATE & SYN_ACTIVITY",
                    Source = "Existing Rules Engine",
                    Description = "Alerts ALT-2026-0890 and ALT-2026-0889 generated.",
                    Category = "Rule"
                }
            ],
            EvidenceItems =
            [
                new IncidentEvidenceItem
                {
                    EvidenceId = "EVD-403",
                    Title = "Packet Velocity Threshold Exceeded (Flow F-10473)",
                    SourceComponent = "Existing Rules Engine",
                    ProtocolInfo = "TCP | 10.0.0.23:44180 -> 172.16.0.10:80",
                    CapturedAt = now.AddMinutes(-5),
                    Explanation = "18,420 forward packets transmitted in 10.7 seconds (1,743.93 pkt/s).",
                    RawFeaturesSummary = "FlowDuration=10.70s | FlowPkts/s=1743.93 | FlowBytes/s=234106.54 | SYN=4812 | ACK=910"
                }
            ],
            Notes = []
        },
        new()
        {
            IncidentId = "#INC-2026-1149",
            Title = "Elevated Outbound SMB Byte Rate & SSH Auth Retries",
            Summary = "Combined review item for HIGH_BYTE_RATE (172.16.0.12 -> 192.168.1.9:445) and resolved SSH brute force test (192.168.1.78).",
            Severity = AlertSeverity.Medium,
            Status = IncidentStatus.New,
            DetectedBy = "Existing Rules Engine + AI Detection",
            AffectedHosts = ["172.16.0.12", "192.168.1.9", "192.168.1.78"],
            FirstSeen = now.AddMinutes(-26),
            LastSeen = now.AddMinutes(-14),
            AiConfidencePercent = null, // Demonstrates "Not Available"
            AiAnomalyScore = null,
            VerificationState = VerificationState.Unverified,
            IsDemoData = true,
            RelatedAlerts = alerts.Where(a => a.RelatedIncidentId == "#INC-2026-1149").ToList(),
            RelatedFlows = flows.Where(f => f.FlowId is "F-10475" or "F-10476").ToList(),
            Timeline =
            [
                new IncidentTimelineEvent
                {
                    Timestamp = now.AddMinutes(-14),
                    Title = "HIGH_BYTE_RATE Alert Logged",
                    Source = "Existing Rules Engine",
                    Description = "4.82 MB transferred over TCP/445 in 28.9s.",
                    Category = "Rule"
                }
            ],
            EvidenceItems = [],
            Notes = []
        }
    ];

    private static List<SiemEventRecord> BuildMockSiemEvents(DateTimeOffset now) =>
    [
        new()
        {
            EventId = "EVT-90121", Timestamp = now.AddMinutes(-2), SourceComponent = "Existing Rules Engine",
            SourceCategory = DetectionSourceCategory.ExistingRulesEngine, EventType = "POSSIBLE_PORT_SCAN",
            Severity = AlertSeverity.Critical, SourceIp = "192.168.1.45", DestinationIp = "10.0.0.1",
            RelatedFlowId = "F-10472", RelatedIncidentId = "#INC-2026-1147",
            Summary = "Rule POSSIBLE_PORT_SCAN matched 198 SYN probes across 142 ports.", IsDemoData = true
        },
        new()
        {
            EventId = "EVT-90120", Timestamp = now.AddMinutes(-3), SourceComponent = "AI Detection",
            SourceCategory = DetectionSourceCategory.AiDetection, EventType = "AI_CLASSIFICATION_PORT_SCAN",
            Severity = AlertSeverity.Critical, SourceIp = "192.168.1.45", DestinationIp = "10.0.0.1",
            RelatedFlowId = "F-10472", RelatedIncidentId = "#INC-2026-1147",
            Summary = "AI ensemble v2.4 predicted Port Scan (Anomaly 0.93, Confidence 95.7%).", IsDemoData = true
        },
        new()
        {
            EventId = "EVT-90119", Timestamp = now.AddMinutes(-5), SourceComponent = "Existing Rules Engine",
            SourceCategory = DetectionSourceCategory.ExistingRulesEngine, EventType = "HIGH_PACKET_RATE",
            Severity = AlertSeverity.High, SourceIp = "10.0.0.23", DestinationIp = "172.16.0.10",
            RelatedFlowId = "F-10473", RelatedIncidentId = "#INC-2026-1148",
            Summary = "Flow packet velocity 1,743.93 pkt/s breached rule threshold.", IsDemoData = true
        },
        new()
        {
            EventId = "EVT-90118", Timestamp = now.AddMinutes(-8), SourceComponent = "Network Monitoring",
            SourceCategory = DetectionSourceCategory.LiveCapture, EventType = "FLOW_COMPLETED",
            Severity = AlertSeverity.Low, SourceIp = "192.168.1.10", DestinationIp = "8.8.8.8",
            RelatedFlowId = "F-10474", RelatedIncidentId = null,
            Summary = "Flow F-10474 completed (UDP/53, 24 packets, CTU Benign profile).", IsDemoData = true
        },
        new()
        {
            EventId = "EVT-90117", Timestamp = now.AddMinutes(-14), SourceComponent = "Existing Rules Engine",
            SourceCategory = DetectionSourceCategory.ExistingRulesEngine, EventType = "HIGH_BYTE_RATE",
            Severity = AlertSeverity.Medium, SourceIp = "172.16.0.12", DestinationIp = "192.168.1.9",
            RelatedFlowId = "F-10475", RelatedIncidentId = "#INC-2026-1149",
            Summary = "SMB transfer throughput reached 170.0 KB/s (unverified).", IsDemoData = true
        },
        new()
        {
            EventId = "EVT-90116", Timestamp = now.AddMinutes(-26), SourceComponent = "AI Detection",
            SourceCategory = DetectionSourceCategory.AiDetection, EventType = "AI_CLASSIFICATION_BRUTE_FORCE",
            Severity = AlertSeverity.Medium, SourceIp = "192.168.1.78", DestinationIp = "10.0.0.5",
            RelatedFlowId = "F-10476", RelatedIncidentId = "#INC-2026-1149",
            Summary = "AI flagged repeated SSH connection churn (42 SYN / 38 FIN).", IsDemoData = true
        }
    ];

    private static List<SiemCorrelationGroup> BuildMockCorrelations(DateTimeOffset now) =>
    [
        new()
        {
            CorrelationId = "COR-301", Title = "Multi-Engine Port Scan Correlation",
            RelatedIncidentId = "#INC-2026-1147", Severity = AlertSeverity.Critical,
            CorrelatedEventCount = 4, CorrelatedFlowCount = 2,
            InvolvedSources = "Network Monitoring + Existing Rules Engine + AI Detection",
            Description = "Linked POSSIBLE_PORT_SCAN rule trigger with AI Port Scan inference on 192.168.1.45.",
            LastUpdated = now.AddMinutes(-2)
        },
        new()
        {
            CorrelationId = "COR-302", Title = "Volumetric SYN / Packet-Rate Burst",
            RelatedIncidentId = "#INC-2026-1148", Severity = AlertSeverity.High,
            CorrelatedEventCount = 3, CorrelatedFlowCount = 1,
            InvolvedSources = "Existing Rules Engine + AI Detection",
            Description = "Correlated HIGH_PACKET_RATE, SYN_ACTIVITY, and AI DoS/DDoS prediction targeting 172.16.0.10:80.",
            LastUpdated = now.AddMinutes(-5)
        },
        new()
        {
            CorrelationId = "COR-303", Title = "Lateral SMB Transfer & SSH Auth Review",
            RelatedIncidentId = "#INC-2026-1149", Severity = AlertSeverity.Medium,
            CorrelatedEventCount = 2, CorrelatedFlowCount = 2,
            InvolvedSources = "Existing Rules Engine + AI Detection",
            Description = "Grouped internal host byte-rate alert with historical SSH brute-force event.",
            LastUpdated = now.AddMinutes(-14)
        }
    ];

    private static List<GeneratedReportRecord> BuildMockReports(DateTimeOffset now) =>
    [
        new()
        {
            ReportId = "RPT-20261202-001", Title = $"Daily Security Report — {now:MMM dd, yyyy}",
            ReportType = ReportType.DailySecurityReport, Format = ExportFormat.Pdf,
            GeneratedAt = now.AddHours(-1), DateRange = "Last 24h",
            Summary = "28 alerts, 248.7K flows, 15 AI detections (Demo / Mock telemetry).", IsDemoData = true
        },
        new()
        {
            ReportId = "RPT-20261130-004", Title = "Weekly Summary — Week 48",
            ReportType = ReportType.WeeklySummary, Format = ExportFormat.Csv,
            GeneratedAt = now.AddDays(-2), DateRange = "Last 7d",
            Summary = "Weekly trend overview across Rules Engine and AI backend.", IsDemoData = true
        },
        new()
        {
            ReportId = "RPT-20261129-002", Title = "CTU-IDSEVAL-6 Rules Validation Statistics",
            ReportType = ReportType.DetectionStatistics, Format = ExportFormat.Pdf,
            GeneratedAt = now.AddDays(-3), DateRange = "Validation Run",
            Summary = "Recorded observed alert outputs across CTU Benign, Malware_1, and PortScan 1-3.", IsDemoData = true
        }
    ];
}
