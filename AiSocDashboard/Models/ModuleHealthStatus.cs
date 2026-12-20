namespace AiSocDashboard.Models;

public sealed class ModuleHealthStatus
{
    public required string ModuleId { get; init; }
    public required string Name { get; init; }
    public required string ComponentDetail { get; init; }
    public ModuleOperationalStatus Status { get; set; }
    public string StatusDisplay => Status switch
    {
        ModuleOperationalStatus.Operational => "Operational",
        ModuleOperationalStatus.Connected => "Connected",
        ModuleOperationalStatus.InProgress => "In Progress",
        ModuleOperationalStatus.Planned => "Planned",
        ModuleOperationalStatus.Disconnected => "Disconnected",
        ModuleOperationalStatus.Error => "Error",
        _ => "Unknown"
    };
    public bool IsMocked { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset? LastChecked { get; set; }
}
