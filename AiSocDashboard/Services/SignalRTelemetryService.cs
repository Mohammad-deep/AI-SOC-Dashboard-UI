using AiSocDashboard.Models;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;

namespace AiSocDashboard.Services;

/// <summary>
/// SignalR real-time telemetry client with auto-reconnect and graceful offline fallback.
/// Only emits live SignalR updates when connected to a real backend hub.
/// When Demo Mode is active, emits clearly labeled simulated heartbeat ticks so charts remain responsive.
/// </summary>
public sealed class SignalRTelemetryService : IRealtimeTelemetryService
{
    private readonly SocConfiguration _config;
    private readonly ILogger<SignalRTelemetryService> _logger;
    private HubConnection? _hubConnection;
    private CancellationTokenSource? _demoLoopCts;

    public bool IsConnected { get; private set; }
    public string ConnectionStateLabel { get; private set; } = "Disconnected";

    public event EventHandler<TelemetryConnectionStateEventArgs>? ConnectionStateChanged;
    public event EventHandler<TrafficRatePoint>? TrafficTickReceived;
    public event EventHandler<SecurityAlert>? AlertReceived;

    public SignalRTelemetryService(SocConfiguration config, ILogger<SignalRTelemetryService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken ct = default)
    {
        await StopAsync();

        if (_config.UseDemoMode)
        {
            IsConnected = false;
            ConnectionStateLabel = "Demo Telemetry (Simulated)";
            RaiseState(false, true, ConnectionStateLabel, null);
            StartDemoHeartbeatLoop();
            return;
        }

        try
        {
            _hubConnection = new HubConnectionBuilder()
                .WithUrl(_config.SignalRHubUrl)
                .WithAutomaticReconnect([TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10)])
                .Build();

            _hubConnection.On<TrafficRatePoint>("TrafficTick", point => TrafficTickReceived?.Invoke(this, point));
            _hubConnection.On<SecurityAlert>("AlertCreated", alert => AlertReceived?.Invoke(this, alert));

            _hubConnection.Reconnecting += ex =>
            {
                IsConnected = false;
                ConnectionStateLabel = "Reconnecting...";
                RaiseState(false, false, ConnectionStateLabel, ex?.Message);
                return Task.CompletedTask;
            };

            _hubConnection.Reconnected += _ =>
            {
                IsConnected = true;
                ConnectionStateLabel = "Live Connected (SignalR)";
                RaiseState(true, false, ConnectionStateLabel, null);
                return Task.CompletedTask;
            };

            _hubConnection.Closed += ex =>
            {
                IsConnected = false;
                ConnectionStateLabel = "Disconnected";
                RaiseState(false, false, ConnectionStateLabel, ex?.Message);
                return Task.CompletedTask;
            };

            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            connectCts.CancelAfter(TimeSpan.FromSeconds(1.5));
            await _hubConnection.StartAsync(connectCts.Token);
            IsConnected = true;
            ConnectionStateLabel = "Live Connected (SignalR)";
            RaiseState(true, false, ConnectionStateLabel, null);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SignalR hub connection failed at {Url}.", _config.SignalRHubUrl);
            IsConnected = false;
            ConnectionStateLabel = "Backend Offline (Disconnected)";
            RaiseState(false, false, ConnectionStateLabel, ex.Message);
        }
    }

    private void StartDemoHeartbeatLoop()
    {
        _demoLoopCts = new CancellationTokenSource();
        var token = _demoLoopCts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Max(3, _config.PollingIntervalSeconds)), token);
                    var incoming = Random.Shared.Next(58, 108);
                    var outgoing = Random.Shared.Next(24, 52);
                    var suspicious = Random.Shared.Next(12, 34);
                    TrafficTickReceived?.Invoke(this, new TrafficRatePoint
                    {
                        TimeLabel = DateTime.Now.ToString("HH:mm:ss"),
                        IncomingKbps = incoming,
                        OutgoingKbps = outgoing,
                        TotalTraffic = incoming + outgoing,
                        SuspiciousTraffic = suspicious
                    });
                }
            }
            catch (OperationCanceledException)
            {
                // Expected on stop
            }
        }, token);
    }

    public async Task StopAsync()
    {
        if (_demoLoopCts is not null)
        {
            await _demoLoopCts.CancelAsync();
            _demoLoopCts.Dispose();
            _demoLoopCts = null;
        }

        if (_hubConnection is not null)
        {
            try
            {
                await _hubConnection.StopAsync();
                await _hubConnection.DisposeAsync();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Ignored error while disposing SignalR hub connection.");
            }
            finally
            {
                _hubConnection = null;
            }
        }

        IsConnected = false;
    }

    private void RaiseState(bool connected, bool demo, string label, string? error) =>
        ConnectionStateChanged?.Invoke(this, new TelemetryConnectionStateEventArgs
        {
            IsConnected = connected,
            IsDemoSimulated = demo,
            StateLabel = label,
            ErrorDetail = error
        });

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }
}
