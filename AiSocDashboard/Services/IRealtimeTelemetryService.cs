using AiSocDashboard.Models;

namespace AiSocDashboard.Services;

public sealed class TelemetryConnectionStateEventArgs : EventArgs
{
    public bool IsConnected { get; init; }
    public bool IsDemoSimulated { get; init; }
    public required string StateLabel { get; init; }
    public string? ErrorDetail { get; init; }
}

public interface IRealtimeTelemetryService : IAsyncDisposable
{
    bool IsConnected { get; }
    string ConnectionStateLabel { get; }

    event EventHandler<TelemetryConnectionStateEventArgs>? ConnectionStateChanged;
    event EventHandler<TrafficRatePoint>? TrafficTickReceived;
    event EventHandler<SecurityAlert>? AlertReceived;

    Task StartAsync(CancellationToken ct = default);
    Task StopAsync();
}
