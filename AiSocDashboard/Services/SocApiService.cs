using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AiSocDashboard.Models;
using Microsoft.Extensions.Logging;

namespace AiSocDashboard.Services;

/// <summary>
/// Live async REST API client targeting the local Python FastAPI backend (default http://127.0.0.1:8000).
/// - Uses a clean 5-second HttpClient timeout and NEVER locks into a persistent offline circuit breaker.
/// - Every Refresh click, mode switch, or Live Mode polling tick attempts a fresh HTTP GET request.
/// - Uses PropertyNameCaseInsensitive + AllowReadingFromString + resilient JsonDocument mappers so minor
///   Python/FastAPI schema variations (camelCase vs snake_case, string numbers, missing optional fields)
///   never throw unhandled JsonException crashes.
/// </summary>
public sealed class SocApiService : ISocApiService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly SocConfiguration _config;
    private readonly MockSocDataService _mock;
    private readonly ILogger<SocApiService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter() }
    };

    public bool IsUsingDemoData { get; private set; }
    public bool IsBackendHealthy { get; private set; }
    public string? LastBackendError { get; private set; }

    public event EventHandler<BackendHealthStatus>? BackendHealthChanged;

    public SocApiService(
        IHttpClientFactory httpClientFactory,
        SocConfiguration config,
        MockSocDataService mock,
        ILogger<SocApiService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _config = config;
        _mock = mock;
        _logger = logger;
        IsUsingDemoData = _config.UseDemoMode;
    }

    private HttpClient CreateClient()
    {
        var baseUrl = string.IsNullOrWhiteSpace(_config.ApiBaseUrl)
            ? "http://127.0.0.1:8000"
            : _config.ApiBaseUrl.Trim();
        var timeoutSec = _config.HttpTimeoutSeconds > 0 ? Math.Clamp(_config.HttpTimeoutSeconds, 2, 30) : 5;

        var client = _httpClientFactory.CreateClient("SocBackend");
        client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(timeoutSec);
        return client;
    }

    private void RaiseHealth(BackendHealthStatus status)
    {
        IsBackendHealthy = status.IsConnected;
        IsUsingDemoData = status.IsDemoMode || (!status.IsConnected && _config.FallbackToDemoWhenOffline);
        BackendHealthChanged?.Invoke(this, status);
    }

    // ==================== 1. GET /api/health ====================
    public async Task<BackendHealthStatus> CheckHealthAsync(CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            LastBackendError = null;
            var demoStatus = new BackendHealthStatus
            {
                IsConnected = false,
                IsDemoMode = true,
                StatusText = "Operational (Demo)",
                CheckedAt = DateTimeOffset.Now
            };
            RaiseHealth(demoStatus);
            return demoStatus;
        }

        try
        {
            using var client = CreateClient();
            using var response = await client.GetAsync("api/health", ct);
            if (response.IsSuccessStatusCode)
            {
                LastBackendError = null;
                var okStatus = new BackendHealthStatus
                {
                    IsConnected = true,
                    IsDemoMode = false,
                    StatusText = "Connected",
                    CheckedAt = DateTimeOffset.Now
                };
                RaiseHealth(okStatus);
                return okStatus;
            }

            LastBackendError = $"GET /api/health returned HTTP {(int)response.StatusCode} ({response.ReasonPhrase}).";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GET /api/health failed.");
            LastBackendError = $"Backend unreachable ({_config.ApiBaseUrl}/api/health): {ex.Message}";
        }

        var offlineStatus = new BackendHealthStatus
        {
            IsConnected = false,
            IsDemoMode = false,
            StatusText = "Backend Offline",
            ErrorDetail = LastBackendError,
            CheckedAt = DateTimeOffset.Now
        };
        RaiseHealth(offlineStatus);
        return offlineStatus;
    }

    // ==================== 2. GET /api/components ====================
    public async Task<List<ModuleHealthStatus>> GetComponentsAsync(CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            return _mock.GetModuleStatuses();
        }

        try
        {
            using var client = CreateClient();
            using var response = await client.GetAsync("api/components", ct);
            response.EnsureSuccessStatusCode();
            var raw = await response.Content.ReadAsStringAsync(ct);

            using var doc = JsonDocument.Parse(raw);
            var list = new List<ModuleHealthStatus>();
            var array = ExtractArray(doc.RootElement, "components", "items", "modules", "data");
            var now = DateTimeOffset.Now;
            int idx = 1;

            foreach (var el in array)
            {
                if (el.ValueKind != JsonValueKind.Object) continue;
                var name = GetString(el, "name", "component", "title") ?? $"Component {idx}";
                var stateRaw = GetString(el, "state", "status") ?? "Operational";
                var detail = GetString(el, "detail", "componentDetail", "description", "notes", "info") ?? "Live backend component";
                var id = GetString(el, "moduleId", "id", "key") ?? $"comp-{idx}";

                list.Add(new ModuleHealthStatus
                {
                    ModuleId = id,
                    Name = name,
                    ComponentDetail = detail,
                    Status = ParseModuleStatus(stateRaw),
                    IsMocked = false,
                    Notes = GetString(el, "notes", "detail") ?? detail,
                    LastChecked = now
                });
                idx++;
            }

            IsUsingDemoData = false;
            return list;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GET /api/components failed.");
            if (!IsBackendHealthy && _config.FallbackToDemoWhenOffline)
            {
                IsUsingDemoData = true;
                return _mock.GetModuleStatuses();
            }

            return [];
        }
    }

    // ==================== 3. GET /api/traffic/summary ====================
    public async Task<DashboardSummary> GetDashboardSummaryAsync(CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            LastBackendError = null;
            return _mock.GetDashboardSummary();
        }

        try
        {
            using var client = CreateClient();
            using var response = await client.GetAsync("api/traffic/summary", ct);
            response.EnsureSuccessStatusCode();
            var raw = await response.Content.ReadAsStringAsync(ct);

            using var doc = JsonDocument.Parse(raw);
            var root = ExtractObject(doc.RootElement, "summary", "data");

            long totalFlows = GetInt64(root, 0, "totalFlows", "total_flows", "flows");
            long activeFlows = GetInt64(root, 0, "activeFlows", "active_flows");
            long packetsSeen = GetInt64(root, 0, "packetsSeen", "packets_seen", "totalPackets", "total_packets");
            long packetsProcessed = GetInt64(root, packetsSeen, "packetsProcessed", "packets_processed");
            long processingErrors = GetInt64(root, 0, "processingErrors", "processing_errors", "errors");
            long captureErrors = GetInt64(root, 0, "captureErrors", "capture_errors");
            double securityScore = GetDouble(root, 98.0, "securityScore", "security_score", "securityPostureScore", "postureScore");
            int activeAlerts = (int)GetInt64(root, 0, "activeAlerts", "active_alerts");
            int criticalAlerts = (int)GetInt64(root, 0, "criticalAlerts", "critical_alerts");
            int? aiDetections = GetNullableInt(root, "aiDetections", "ai_detections", "aiResultsCount");

            string postureLabel = GetString(root, "securityPostureLabel", "postureLabel", "postureStatus")
                ?? (securityScore >= 85 ? "Secure" : securityScore >= 60 ? "Guarded" : "At Risk");

            IsUsingDemoData = false;
            LastBackendError = null;

            return new DashboardSummary
            {
                TotalFlows = totalFlows,
                ActiveFlows = activeFlows,
                PacketsSeen = packetsSeen,
                PacketsProcessed = packetsProcessed,
                ProcessingErrors = processingErrors,
                CaptureErrors = captureErrors,
                SecurityPostureScore = Math.Clamp(securityScore, 0, 100),
                SecurityPostureLabel = postureLabel,
                ActiveAlerts = activeAlerts,
                CriticalAlerts = criticalAlerts,
                AiDetections = aiDetections,
                TotalFlowsDeltaPct = GetDouble(root, 0.0, "totalFlowsDeltaPct", "total_flows_delta_pct"),
                ActiveAlertsDeltaPct = GetDouble(root, 0.0, "activeAlertsDeltaPct", "active_alerts_delta_pct"),
                CriticalAlertsDeltaPct = GetDouble(root, 0.0, "criticalAlertsDeltaPct", "critical_alerts_delta_pct"),
                AiDetectionsDeltaPct = GetNullableDouble(root, "aiDetectionsDeltaPct", "ai_detections_delta_pct"),
                BackendConnected = true,
                LastUpdated = DateTimeOffset.Now,
                IsDemoData = false,
                PostureChecks =
                [
                    new PostureCheckItem { Label = "Live FastAPI Backend Connected", IsHealthy = true },
                    new PostureCheckItem { Label = processingErrors == 0 ? "Zero Processing Errors Reported" : $"{processingErrors} Processing Errors Logged", IsHealthy = processingErrors == 0 },
                    new PostureCheckItem { Label = criticalAlerts == 0 ? "No Critical Alerts Active" : $"{criticalAlerts} Critical Alerts Require Triage", IsHealthy = criticalAlerts == 0 }
                ]
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GET /api/traffic/summary failed.");
            LastBackendError = $"GET /api/traffic/summary failed: {ex.Message}";
            if (!IsBackendHealthy && _config.FallbackToDemoWhenOffline)
            {
                IsUsingDemoData = true;
                return _mock.GetDashboardSummary();
            }

            return new DashboardSummary
            {
                BackendConnected = IsBackendHealthy,
                IsDemoData = false,
                LastUpdated = DateTimeOffset.Now,
                SecurityPostureScore = 0,
                SecurityPostureLabel = "Unavailable"
            };
        }
    }

    // ==================== 4. GET /api/alerts ====================
    public async Task<List<SecurityAlert>> GetAlertsAsync(AlertQueryFilter? filter = null, CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            return _mock.GetAlerts(filter);
        }

        try
        {
            using var client = CreateClient();
            using var response = await client.GetAsync("api/alerts", ct);
            response.EnsureSuccessStatusCode();
            var raw = await response.Content.ReadAsStringAsync(ct);

            using var doc = JsonDocument.Parse(raw);
            var array = ExtractArray(doc.RootElement, "alerts", "items", "data");
            var alerts = new List<SecurityAlert>();
            int idx = 1;

            foreach (var el in array)
            {
                if (el.ValueKind != JsonValueKind.Object) continue;
                var sourceRaw = GetString(el, "sourceComponentDisplay", "sourceComponent", "source_component", "source", "component") ?? "Rules Engine";
                var severityRaw = GetString(el, "severity", "level") ?? "Medium";
                var statusRaw = GetString(el, "status", "state") ?? "New";
                var verRaw = GetString(el, "verificationState", "verification_state", "verification") ?? "SuspiciousReviewNeeded";
                var detectionType = GetString(el, "detectionType", "detection_type", "type", "rule", "title", "name") ?? "Security Alert";

                alerts.Add(new SecurityAlert
                {
                    AlertId = GetString(el, "alertId", "alert_id", "id") ?? $"ALT-LIVE-{idx:D4}",
                    Timestamp = GetDateTimeOffset(el, DateTimeOffset.Now, "timestamp", "createdAt", "created_at", "time"),
                    Severity = ParseSeverity(severityRaw),
                    DetectionType = detectionType,
                    RuleOrModelName = GetString(el, "ruleOrModelName", "rule_or_model", "ruleName", "rule", "model") ?? detectionType,
                    SourceCategory = ParseDetectionSource(sourceRaw),
                    SourceComponentDisplay = sourceRaw,
                    SourceIp = GetString(el, "sourceIp", "source_ip", "srcIp", "src_ip", "source") ?? "Not Available",
                    DestinationIp = GetString(el, "destinationIp", "destination_ip", "dstIp", "dst_ip", "destination") ?? "Not Available",
                    SourcePort = (int)GetInt64(el, 0, "sourcePort", "source_port", "srcPort", "src_port"),
                    DestinationPort = (int)GetInt64(el, 0, "destinationPort", "destination_port", "dstPort", "dst_port"),
                    Protocol = GetString(el, "protocol", "proto") ?? "TCP",
                    RelatedFlowId = GetString(el, "relatedFlowId", "related_flow_id", "flowId", "flow_id") ?? "Not Available",
                    RelatedIncidentId = GetString(el, "relatedIncidentId", "related_incident_id", "incidentId", "incident_id"),
                    Explanation = GetString(el, "explanation", "reason", "description", "message"),
                    EvidenceSummary = GetString(el, "evidenceSummary", "evidence_summary", "evidence"),
                    VerificationState = ParseVerificationState(verRaw),
                    Status = ParseAlertStatus(statusRaw),
                    Provenance = DataSourceProvenance.RulesEngine,
                    IsDemoData = false
                });
                idx++;
            }

            IsUsingDemoData = false;
            return alerts;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GET /api/alerts failed.");
            if (!IsBackendHealthy && _config.FallbackToDemoWhenOffline)
            {
                IsUsingDemoData = true;
                return _mock.GetAlerts(filter);
            }

            return [];
        }
    }

    // ==================== 5. GET /api/ai/results ====================
    public async Task<List<AiAnalysisResult>> GetAiResultsAsync(CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            return _mock.GetAiResults();
        }

        try
        {
            using var client = CreateClient();
            using var response = await client.GetAsync("api/ai/results", ct);
            response.EnsureSuccessStatusCode();
            var raw = await response.Content.ReadAsStringAsync(ct);

            using var doc = JsonDocument.Parse(raw);
            var array = ExtractArray(doc.RootElement, "results", "items", "detections", "data");
            var results = new List<AiAnalysisResult>();
            int idx = 1;

            foreach (var el in array)
            {
                if (el.ValueKind != JsonValueKind.Object) continue;

                double? confidence = GetNullableDouble(el, "modelConfidencePercent", "model_confidence_percent", "modelConfidence", "model_confidence", "confidence");
                if (confidence.HasValue && confidence.Value > 0.0 && confidence.Value <= 1.0)
                    confidence = Math.Round(confidence.Value * 100.0, 1);

                double? anomalyScore = GetNullableDouble(el, "anomalyScore", "anomaly_score", "score");
                var predictedClass = GetString(el, "predictedClass", "predicted_class", "attackClass", "attack_class", "classification", "label");
                bool isSuspicious = GetBool(el, !string.Equals(predictedClass, "Normal", StringComparison.OrdinalIgnoreCase) && !string.Equals(predictedClass, "Benign", StringComparison.OrdinalIgnoreCase),
                    "isSuspicious", "is_suspicious", "suspicious", "isMalicious", "detected");

                var features = new List<FeatureContributionItem>();
                if (TryGetPropertyIgnoreCase(el, out var featEl, "topFeatures", "top_features", "features") && featEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var f in featEl.EnumerateArray())
                    {
                        if (f.ValueKind != JsonValueKind.Object) continue;
                        features.Add(new FeatureContributionItem
                        {
                            FeatureName = GetString(f, "featureName", "feature_name", "name") ?? "Feature",
                            NormalizedImportance = GetDouble(f, 0.5, "normalizedImportance", "importance", "weight", "score"),
                            ObservedValue = GetString(f, "observedValue", "observed_value", "value") ?? "Not Available"
                        });
                    }
                }

                AiVsRulesComparison? comparison = null;
                if (TryGetPropertyIgnoreCase(el, out var cmpEl, "rulesComparison", "rules_comparison", "comparison") && cmpEl.ValueKind == JsonValueKind.Object)
                {
                    comparison = new AiVsRulesComparison
                    {
                        FlowId = GetString(cmpEl, "flowId", "flow_id") ?? GetString(el, "flowId", "flow_id") ?? "N/A",
                        ExistingRulesResult = GetString(cmpEl, "existingRulesResult", "rulesResult", "rules_result") ?? "Not Available",
                        ExistingRulesTriggered = GetBool(cmpEl, false, "existingRulesTriggered", "rulesTriggered"),
                        AnomalyRulesStatus = GetString(cmpEl, "anomalyRulesStatus", "anomaly_rules_status") ?? "In Progress",
                        AiModelResult = GetString(cmpEl, "aiModelResult", "aiResult", "ai_result") ?? (predictedClass ?? "Not Available"),
                        AiModelFlagged = isSuspicious,
                        Agreement = ParseAgreement(GetString(cmpEl, "agreement") ?? "NotAvailable"),
                        SupportingEvidence = GetString(cmpEl, "supportingEvidence", "evidence")
                    };
                }

                results.Add(new AiAnalysisResult
                {
                    ResultId = GetString(el, "resultId", "result_id", "id") ?? $"AI-LIVE-{idx:D3}",
                    FlowId = GetString(el, "flowId", "flow_id") ?? "Not Available",
                    SourceIp = GetString(el, "sourceIp", "source_ip", "srcIp") ?? "Not Available",
                    DestinationIp = GetString(el, "destinationIp", "destination_ip", "dstIp") ?? "Not Available",
                    IsSuspicious = isSuspicious,
                    PredictedClass = predictedClass,
                    AnomalyScore = anomalyScore,
                    ModelConfidencePercent = confidence,
                    ModelVersion = GetString(el, "modelVersion", "model_version", "version"),
                    PredictionTimestamp = GetDateTimeOffset(el, DateTimeOffset.Now, "predictionTimestamp", "prediction_timestamp", "timestamp", "createdAt"),
                    Explanation = GetString(el, "explanation", "reason", "details"),
                    TopFeatures = features,
                    RulesComparison = comparison,
                    IsDemoData = false
                });
                idx++;
            }

            IsUsingDemoData = false;
            return results;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GET /api/ai/results failed.");
            if (!IsBackendHealthy && _config.FallbackToDemoWhenOffline)
            {
                IsUsingDemoData = true;
                return _mock.GetAiResults();
            }

            return [];
        }
    }

    // ==================== GENERIC HELPER FOR OTHER ENDPOINTS ====================
    private async Task<T> ExecuteGetAsync<T>(string endpoint, Func<T> demoFallback, Func<T>? liveEmptyFallback, CancellationToken ct)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            LastBackendError = null;
            return demoFallback();
        }

        try
        {
            using var client = CreateClient();
            var result = await client.GetFromJsonAsync<T>(endpoint, JsonOptions, ct);
            if (result is not null)
            {
                IsUsingDemoData = false;
                return result;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Backend GET {Endpoint} failed.", endpoint);
            if (!IsBackendHealthy && _config.FallbackToDemoWhenOffline)
            {
                IsUsingDemoData = true;
                return demoFallback();
            }
        }

        return liveEmptyFallback is not null ? liveEmptyFallback() : demoFallback();
    }

    public Task<PagedResult<NetworkFlowRecord>> GetTrafficFlowsAsync(string? search, string? protocol, int page, int pageSize, CancellationToken ct = default)
    {
        var qs = $"api/traffic/flows?page={page}&pageSize={pageSize}" +
                 (string.IsNullOrWhiteSpace(search) ? "" : $"&search={Uri.EscapeDataString(search)}") +
                 (string.IsNullOrWhiteSpace(protocol) || protocol == "All" ? "" : $"&protocol={Uri.EscapeDataString(protocol)}");
        return ExecuteGetAsync(qs, () => _mock.GetTrafficFlows(search, protocol, page, pageSize),
            () => new PagedResult<NetworkFlowRecord> { Items = [], Page = page, PageSize = pageSize, TotalCount = 0, IsDemoData = false }, ct);
    }

    public Task<List<ProtocolDistributionItem>> GetProtocolDistributionAsync(CancellationToken ct = default) =>
        ExecuteGetAsync("api/traffic/protocols", () => _mock.GetProtocolDistribution(), () => [], ct);

    public Task<List<TrafficRatePoint>> GetTrafficHistoryAsync(string timeframe = "1h", CancellationToken ct = default) =>
        ExecuteGetAsync($"api/traffic/history?range={Uri.EscapeDataString(timeframe)}", () => _mock.GetTrafficHistory(timeframe),
            () => _mock.GetTrafficHistory(timeframe), ct);

    public Task<CaptureStatusSnapshot> GetCaptureStatusAsync(CancellationToken ct = default) =>
        ExecuteGetAsync("api/traffic/capture/status", () => _mock.GetCaptureStatus(),
            () => new CaptureStatusSnapshot { State = IsBackendHealthy ? CaptureState.Running : CaptureState.Disconnected, IsDemoData = false }, ct);

    public async Task<CaptureStatusSnapshot> StartCaptureAsync(string interfaceName, CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            await Task.Delay(150, ct);
            return _mock.StartCapture(interfaceName);
        }

        try
        {
            using var client = CreateClient();
            var response = await client.PostAsJsonAsync("api/traffic/capture/start", new { interfaceName }, ct);
            response.EnsureSuccessStatusCode();
            var status = await response.Content.ReadFromJsonAsync<CaptureStatusSnapshot>(JsonOptions, ct);
            IsUsingDemoData = false;
            return status ?? new CaptureStatusSnapshot { InterfaceName = interfaceName, State = CaptureState.Running, IsDemoData = false };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "POST api/traffic/capture/start failed.");
            LastBackendError = $"Failed to start capture on backend: {ex.Message}";
            if (!IsBackendHealthy && _config.FallbackToDemoWhenOffline)
            {
                IsUsingDemoData = true;
                return _mock.StartCapture(interfaceName);
            }

            return new CaptureStatusSnapshot
            {
                InterfaceName = interfaceName,
                State = CaptureState.Error,
                IsDemoData = false,
                StatusMessage = LastBackendError
            };
        }
    }

    public async Task<CaptureStatusSnapshot> StopCaptureAsync(CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            await Task.Delay(120, ct);
            return _mock.StopCapture();
        }

        try
        {
            using var client = CreateClient();
            var response = await client.PostAsync("api/traffic/capture/stop", null, ct);
            response.EnsureSuccessStatusCode();
            var status = await response.Content.ReadFromJsonAsync<CaptureStatusSnapshot>(JsonOptions, ct);
            IsUsingDemoData = false;
            return status ?? new CaptureStatusSnapshot { State = CaptureState.Stopped, IsDemoData = false };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "POST api/traffic/capture/stop failed.");
            LastBackendError = $"Failed to stop capture on backend: {ex.Message}";
            if (!IsBackendHealthy && _config.FallbackToDemoWhenOffline)
            {
                IsUsingDemoData = true;
                return _mock.StopCapture();
            }

            return new CaptureStatusSnapshot
            {
                State = CaptureState.Error,
                IsDemoData = false,
                StatusMessage = LastBackendError
            };
        }
    }

    public async Task<OfflinePcapAnalysisResult> AnalyzeOfflinePcapAsync(string filePath, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            return await _mock.AnalyzeOfflinePcapAsync(filePath, progress, ct);
        }

        try
        {
            progress?.Report(25);
            using var client = CreateClient();
            var response = await client.PostAsJsonAsync("api/traffic/pcap/analyze", new { filePath }, ct);
            response.EnsureSuccessStatusCode();
            progress?.Report(90);
            var result = await response.Content.ReadFromJsonAsync<OfflinePcapAnalysisResult>(JsonOptions, ct);
            progress?.Report(100);
            if (result is not null)
            {
                IsUsingDemoData = false;
                return result;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "POST api/traffic/pcap/analyze failed.");
            LastBackendError = $"Offline PCAP backend unavailable: {ex.Message}";
            if (!_config.FallbackToDemoWhenOffline) throw;
        }

        IsUsingDemoData = true;
        return await _mock.AnalyzeOfflinePcapAsync(filePath, progress, ct);
    }

    public Task<SecurityAlert?> GetAlertByIdAsync(string alertId, CancellationToken ct = default) =>
        ExecuteGetAsync($"api/alerts/{Uri.EscapeDataString(alertId)}", () => _mock.GetAlertById(alertId), () => null, ct);

    public async Task<AlertSeveritySummary> GetAlertsSummaryAsync(CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            return _mock.GetAlertsSummary();
        }

        var liveAlerts = await GetAlertsAsync(null, ct);
        return new AlertSeveritySummary
        {
            CriticalCount = liveAlerts.Count(a => a.Severity == AlertSeverity.Critical),
            HighCount = liveAlerts.Count(a => a.Severity == AlertSeverity.High),
            MediumCount = liveAlerts.Count(a => a.Severity == AlertSeverity.Medium),
            LowCount = liveAlerts.Count(a => a.Severity == AlertSeverity.Low)
        };
    }

    public async Task<bool> UpdateAlertStatusAsync(string alertId, AlertStatus newStatus, CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            return _mock.UpdateAlertStatus(alertId, newStatus);
        }

        try
        {
            using var client = CreateClient();
            var req = new HttpRequestMessage(HttpMethod.Patch, $"api/alerts/{Uri.EscapeDataString(alertId)}/status")
            {
                Content = JsonContent.Create(new { status = newStatus.ToString() })
            };
            var response = await client.SendAsync(req, ct);
            response.EnsureSuccessStatusCode();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PATCH api/alerts/{AlertId}/status failed.", alertId);
            return !IsBackendHealthy && _config.FallbackToDemoWhenOffline && _mock.UpdateAlertStatus(alertId, newStatus);
        }
    }

    public Task<List<IncidentRecord>> GetIncidentsAsync(CancellationToken ct = default) =>
        ExecuteGetAsync("api/incidents", () => _mock.GetIncidents(), () => [], ct);

    public Task<IncidentRecord?> GetIncidentByIdAsync(string incidentId, CancellationToken ct = default) =>
        ExecuteGetAsync($"api/incidents/{Uri.EscapeDataString(incidentId)}", () => _mock.GetIncidentById(incidentId), () => null, ct);

    public Task<List<IncidentTimelineEvent>> GetIncidentTimelineAsync(string incidentId, CancellationToken ct = default) =>
        ExecuteGetAsync($"api/incidents/{Uri.EscapeDataString(incidentId)}/timeline",
            () => _mock.GetIncidentById(incidentId)?.Timeline ?? [], () => [], ct);

    public async Task<AnalystNote> AddIncidentNoteAsync(string incidentId, string content, string author, CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            return _mock.AddIncidentNote(incidentId, content, author);
        }

        try
        {
            using var client = CreateClient();
            var response = await client.PostAsJsonAsync($"api/incidents/{Uri.EscapeDataString(incidentId)}/notes",
                new { author, content }, ct);
            response.EnsureSuccessStatusCode();
            var note = await response.Content.ReadFromJsonAsync<AnalystNote>(JsonOptions, ct);
            if (note is not null) return note;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "POST api/incidents/{IncidentId}/notes failed.", incidentId);
            if (!_config.FallbackToDemoWhenOffline) throw;
        }

        return _mock.AddIncidentNote(incidentId, content, author);
    }

    public async Task<bool> UpdateIncidentStatusAsync(string incidentId, IncidentStatus newStatus, CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            return _mock.UpdateIncidentStatus(incidentId, newStatus);
        }

        try
        {
            using var client = CreateClient();
            var req = new HttpRequestMessage(HttpMethod.Patch, $"api/incidents/{Uri.EscapeDataString(incidentId)}/status")
            {
                Content = JsonContent.Create(new { status = newStatus.ToString() })
            };
            var response = await client.SendAsync(req, ct);
            response.EnsureSuccessStatusCode();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PATCH api/incidents/{IncidentId}/status failed.", incidentId);
            return !IsBackendHealthy && _config.FallbackToDemoWhenOffline && _mock.UpdateIncidentStatus(incidentId, newStatus);
        }
    }

    public Task<AiAnalysisResult?> GetAiResultByIdAsync(string resultId, CancellationToken ct = default) =>
        ExecuteGetAsync($"api/ai/results/{Uri.EscapeDataString(resultId)}", () => _mock.GetAiResultById(resultId), () => null, ct);

    public Task<AiStatisticsSnapshot> GetAiStatisticsAsync(CancellationToken ct = default) =>
        ExecuteGetAsync("api/ai/statistics", () => _mock.GetAiStatistics(), () => new AiStatisticsSnapshot { IsDemoData = false }, ct);

    public Task<List<SiemEventRecord>> GetSiemEventsAsync(string? search = null, DetectionSourceCategory? source = null, AlertSeverity? severity = null, CancellationToken ct = default) =>
        ExecuteGetAsync("api/siem/events", () => _mock.GetSiemEvents(search, source, severity), () => [], ct);

    public Task<List<SiemCorrelationGroup>> GetSiemCorrelationsAsync(CancellationToken ct = default) =>
        ExecuteGetAsync("api/siem/correlations", () => _mock.GetSiemCorrelations(), () => [], ct);

    public Task<SiemAnalyticsSnapshot> GetSiemStatisticsAsync(CancellationToken ct = default) =>
        ExecuteGetAsync("api/siem/statistics", () => _mock.GetSiemStatistics(),
            () => new SiemAnalyticsSnapshot
            {
                SiemModuleStatus = ModuleOperationalStatus.Planned,
                IntegrationStatusMessage = "Live backend connected; SIEM module is in Planned phase.",
                IsDemoData = false
            }, ct);

    public Task<List<GeneratedReportRecord>> GetReportsAsync(CancellationToken ct = default) =>
        ExecuteGetAsync("api/reports", () => _mock.GetReports(), () => [], ct);

    public async Task<GeneratedReportRecord> GenerateReportAsync(ReportGenerationRequest request, CancellationToken ct = default)
    {
        if (_config.UseDemoMode)
        {
            IsUsingDemoData = true;
            await Task.Delay(180, ct);
            return _mock.GenerateReport(request);
        }

        try
        {
            using var client = CreateClient();
            var response = await client.PostAsJsonAsync("api/reports/generate", request, ct);
            response.EnsureSuccessStatusCode();
            var created = await response.Content.ReadFromJsonAsync<GeneratedReportRecord>(JsonOptions, ct);
            if (created is not null) return created;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "POST api/reports/generate failed.");
            if (!_config.FallbackToDemoWhenOffline) throw;
        }

        return _mock.GenerateReport(request);
    }

    public IReadOnlyList<CtuValidationReferenceRow> GetCtuValidationReference() =>
        _mock.GetCtuValidationReference();

    // ==================== RESILIENT JSON PARSING HELPERS ====================
    private static JsonElement ExtractObject(JsonElement root, params string[] wrapperNames)
    {
        if (root.ValueKind != JsonValueKind.Object) return root;
        foreach (var name in wrapperNames)
        {
            if (TryGetPropertyIgnoreCase(root, out var child, name) && child.ValueKind == JsonValueKind.Object)
                return child;
        }
        return root;
    }

    private static IEnumerable<JsonElement> ExtractArray(JsonElement root, params string[] wrapperNames)
    {
        if (root.ValueKind == JsonValueKind.Array)
            return root.EnumerateArray().ToList();

        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (var name in wrapperNames)
            {
                if (TryGetPropertyIgnoreCase(root, out var child, name) && child.ValueKind == JsonValueKind.Array)
                    return child.EnumerateArray().ToList();
            }
        }

        return [];
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement obj, out JsonElement value, params string[] names)
    {
        if (obj.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in obj.EnumerateObject())
            {
                foreach (var name in names)
                {
                    if (prop.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    {
                        value = prop.Value;
                        return true;
                    }
                }
            }
        }

        value = default;
        return false;
    }

    private static string? GetString(JsonElement obj, params string[] names)
    {
        if (!TryGetPropertyIgnoreCase(obj, out var el, names)) return null;
        return el.ValueKind switch
        {
            JsonValueKind.String => el.GetString(),
            JsonValueKind.Number => el.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null
        };
    }

    private static long GetInt64(JsonElement obj, long fallback, params string[] names)
    {
        if (!TryGetPropertyIgnoreCase(obj, out var el, names)) return fallback;
        if (el.ValueKind == JsonValueKind.Number)
        {
            if (el.TryGetInt64(out var l)) return l;
            if (el.TryGetDouble(out var d)) return (long)Math.Round(d);
        }
        else if (el.ValueKind == JsonValueKind.String)
        {
            var str = el.GetString();
            if (long.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out var l)) return l;
            if (double.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out var d)) return (long)Math.Round(d);
        }
        return fallback;
    }

    private static int? GetNullableInt(JsonElement obj, params string[] names)
    {
        if (!TryGetPropertyIgnoreCase(obj, out var el, names) || el.ValueKind == JsonValueKind.Null) return null;
        if (el.ValueKind == JsonValueKind.Number)
        {
            if (el.TryGetInt32(out var i)) return i;
            if (el.TryGetDouble(out var d)) return (int)Math.Round(d);
        }
        else if (el.ValueKind == JsonValueKind.String &&
                 double.TryParse(el.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
        {
            return (int)Math.Round(d);
        }
        return null;
    }

    private static double GetDouble(JsonElement obj, double fallback, params string[] names) =>
        GetNullableDouble(obj, names) ?? fallback;

    private static double? GetNullableDouble(JsonElement obj, params string[] names)
    {
        if (!TryGetPropertyIgnoreCase(obj, out var el, names) || el.ValueKind == JsonValueKind.Null) return null;
        if (el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out var d)) return d;
        if (el.ValueKind == JsonValueKind.String &&
            double.TryParse(el.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
            return parsed;
        return null;
    }

    private static bool GetBool(JsonElement obj, bool fallback, params string[] names)
    {
        if (!TryGetPropertyIgnoreCase(obj, out var el, names)) return fallback;
        return el.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String when bool.TryParse(el.GetString(), out var b) => b,
            JsonValueKind.Number when el.TryGetInt32(out var i) => i != 0,
            _ => fallback
        };
    }

    private static DateTimeOffset GetDateTimeOffset(JsonElement obj, DateTimeOffset fallback, params string[] names)
    {
        var raw = GetString(obj, names);
        if (!string.IsNullOrWhiteSpace(raw) &&
            DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dt))
        {
            return dt;
        }
        return fallback;
    }

    private static ModuleOperationalStatus ParseModuleStatus(string raw)
    {
        var norm = raw.Trim().ToLowerInvariant().Replace("_", "").Replace(" ", "");
        return norm switch
        {
            "operational" or "active" or "online" or "ok" or "running" or "healthy" => ModuleOperationalStatus.Operational,
            "connected" or "live" => ModuleOperationalStatus.Connected,
            "inprogress" or "wip" or "building" or "developing" => ModuleOperationalStatus.InProgress,
            "planned" or "pending" or "roadmap" => ModuleOperationalStatus.Planned,
            "error" or "failed" or "degraded" => ModuleOperationalStatus.Error,
            _ => ModuleOperationalStatus.Disconnected
        };
    }

    private static AlertSeverity ParseSeverity(string raw)
    {
        var norm = raw.Trim().ToLowerInvariant();
        if (norm.Contains("crit")) return AlertSeverity.Critical;
        if (norm.Contains("high")) return AlertSeverity.High;
        if (norm.Contains("med")) return AlertSeverity.Medium;
        return AlertSeverity.Low;
    }

    private static AlertStatus ParseAlertStatus(string raw)
    {
        var norm = raw.Trim().ToLowerInvariant().Replace(" ", "").Replace("_", "");
        return norm switch
        {
            "investigating" or "inprogress" or "review" => AlertStatus.Investigating,
            "resolved" or "closed" => AlertStatus.Resolved,
            "falsepositive" or "fp" or "dismissed" => AlertStatus.FalsePositive,
            _ => AlertStatus.New
        };
    }

    private static DetectionSourceCategory ParseDetectionSource(string raw)
    {
        var norm = raw.Trim().ToLowerInvariant();
        if (norm.Contains("ai") || norm.Contains("ml") || norm.Contains("model")) return DetectionSourceCategory.AiDetection;
        if (norm.Contains("anom")) return DetectionSourceCategory.AnomalyRulesEngine;
        if (norm.Contains("siem") || norm.Contains("correl")) return DetectionSourceCategory.SiemCorrelation;
        if (norm.Contains("pcap")) return DetectionSourceCategory.OfflinePcap;
        if (norm.Contains("live") || norm.Contains("sniff") || norm.Contains("capture")) return DetectionSourceCategory.LiveCapture;
        return DetectionSourceCategory.ExistingRulesEngine;
    }

    private static VerificationState ParseVerificationState(string raw)
    {
        var norm = raw.Trim().ToLowerInvariant();
        if (norm.Contains("confirm")) return VerificationState.Confirmed;
        if (norm.Contains("suspicious") || norm.Contains("review")) return VerificationState.SuspiciousReviewNeeded;
        return VerificationState.Unverified;
    }

    private static AiAgreementState ParseAgreement(string raw)
    {
        var norm = raw.Trim().ToLowerInvariant();
        if (norm.Contains("disagree")) return AiAgreementState.Disagreement;
        if (norm.Contains("agree")) return AiAgreementState.Agreement;
        if (norm.Contains("part")) return AiAgreementState.Partial;
        return AiAgreementState.NotAvailable;
    }
}
