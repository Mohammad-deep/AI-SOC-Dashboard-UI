namespace AiSocDashboard.Models;

public enum SocPage
{
    Overview,
    NetworkMonitoring,
    AlertsDetection,
    IncidentInvestigation,
    AiAnalysis,
    SiemReports
}

public enum AlertSeverity
{
    Low,
    Medium,
    High,
    Critical
}

public enum AlertStatus
{
    New,
    Investigating,
    Resolved,
    FalsePositive
}

/// <summary>
/// Preserves the distinction between suspicious/unverified observations and confirmed attacks.
/// A suspicious observation is NEVER automatically promoted to Confirmed without analyst action.
/// </summary>
public enum VerificationState
{
    Unverified,
    SuspiciousReviewNeeded,
    Confirmed
}

public enum IncidentStatus
{
    New,
    Investigating,
    ConfirmedAttack,
    Resolved,
    FalsePositive
}

public enum ModuleOperationalStatus
{
    Operational,
    Connected,
    InProgress,
    Planned,
    Disconnected,
    Error
}

public enum CaptureState
{
    Stopped,
    Running,
    Error,
    Disconnected
}

public enum DetectionSourceCategory
{
    ExistingRulesEngine,
    AnomalyRulesEngine,
    AiDetection,
    SiemCorrelation,
    LiveCapture,
    OfflinePcap
}

public enum DataSourceProvenance
{
    LiveCapture,
    OfflinePcap,
    RulesEngine,
    AnomalyDetection,
    AiBackend,
    Siem,
    DemoMock
}

/// <summary>
/// Preserves explicit dataset label provenance.
/// BACKGROUND is kept strictly distinct from BENIGN; unverified traffic is never inferred as BENIGN.
/// </summary>
public enum DatasetLabelProvenance
{
    UnknownUnverified,
    Background,
    Benign,
    Suspicious,
    MaliciousConfirmed
}

public enum AiAgreementState
{
    Agreement,
    Disagreement,
    Partial,
    NotAvailable
}

public enum ReportType
{
    DailySecurityReport,
    WeeklySummary,
    DetectionStatistics,
    IncidentReport
}

public enum ExportFormat
{
    Pdf,
    Csv
}
