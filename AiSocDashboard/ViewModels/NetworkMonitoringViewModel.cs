using System.Collections.ObjectModel;
using AiSocDashboard.Models;
using AiSocDashboard.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.Win32;
using SkiaSharp;

namespace AiSocDashboard.ViewModels;

public sealed partial class NetworkMonitoringViewModel : ViewModelBase
{
    private readonly ISocApiService _api;

    // Mode separation: Live Monitoring (0) vs Offline PCAP Analysis (1)
    [ObservableProperty] private int _selectedModeIndex;
    public bool IsLiveMode => SelectedModeIndex == 0;
    public bool IsOfflinePcapMode => SelectedModeIndex == 1;

    partial void OnSelectedModeIndexChanged(int value)
    {
        OnPropertyChanged(nameof(IsLiveMode));
        OnPropertyChanged(nameof(IsOfflinePcapMode));
    }

    // Live capture controls & telemetry
    public ObservableCollection<string> AvailableInterfaces { get; } = ["eth1", "eth0", "Wi-Fi", "Loopback"];
    [ObservableProperty] private string _selectedInterface = "eth1";
    [ObservableProperty] private CaptureStatusSnapshot _captureStatus = new();
    [ObservableProperty] private bool _isCaptureActionBusy;

    // Live flow filters & pagination
    [ObservableProperty] private string _flowSearchText = string.Empty;
    public ObservableCollection<string> ProtocolFilters { get; } = ["All", "TCP", "UDP", "ICMP"];
    [ObservableProperty] private string _selectedProtocolFilter = "All";
    [ObservableProperty] private int _currentPage = 1;
    [ObservableProperty] private int _totalPages = 1;
    [ObservableProperty] private int _totalFlowRecords;
    [ObservableProperty] private NetworkFlowRecord? _selectedLiveFlow;
    [ObservableProperty] private bool _isFlowDetailOpen = true;

    public ObservableCollection<NetworkFlowRecord> LiveFlows { get; } = [];
    public ObservableCollection<ProtocolDistributionItem> ProtocolBreakdown { get; } = [];

    // LiveCharts2 charts
    [ObservableProperty] private ISeries[] _realtimeTrafficSeries = [];
    [ObservableProperty] private Axis[] _trafficXAxes = [];
    [ObservableProperty] private Axis[] _trafficYAxes = [];
    [ObservableProperty] private ISeries[] _protocolDonutSeries = [];

    // Offline PCAP isolated workflow (never merged with live totals)
    [ObservableProperty] private string _selectedPcapFilePath = string.Empty;
    [ObservableProperty] private int _pcapProgressPercent;
    [ObservableProperty] private bool _isPcapProcessing;
    [ObservableProperty] private OfflinePcapAnalysisResult? _offlineResult;
    [ObservableProperty] private NetworkFlowRecord? _selectedOfflineFlow;
    public ObservableCollection<NetworkFlowRecord> OfflineFlows { get; } = [];
    public ObservableCollection<string> OfflineProtocolEvents { get; } = [];

    public NetworkMonitoringViewModel(ISocApiService api)
    {
        _api = api;
    }

    public override async Task InitializeAsync(string? contextId = null)
    {
        await RefreshLiveAsync();
    }

    [RelayCommand]
    private void SwitchMode(string mode)
    {
        SelectedModeIndex = mode.Equals("Offline", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
    }

    [RelayCommand]
    private async Task RefreshLiveAsync()
    {
        if (IsLoading) return;
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            CaptureStatus = await _api.GetCaptureStatusAsync();
            IsDemoData = CaptureStatus.IsDemoData || _api.IsUsingDemoData;

            var protocols = await _api.GetProtocolDistributionAsync();
            ProtocolBreakdown.Clear();
            foreach (var p in protocols) ProtocolBreakdown.Add(p);
            BuildProtocolDonut(protocols);

            var history = await _api.GetTrafficHistoryAsync("1h");
            BuildTrafficChart(history);

            await LoadFlowsPageAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load network telemetry: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task LoadFlowsPageAsync()
    {
        try
        {
            var paged = await _api.GetTrafficFlowsAsync(FlowSearchText, SelectedProtocolFilter, CurrentPage, 10);
            LiveFlows.Clear();
            foreach (var flow in paged.Items) LiveFlows.Add(flow);
            TotalPages = paged.TotalPages;
            TotalFlowRecords = paged.TotalCount;
            if (SelectedLiveFlow is null && LiveFlows.Count > 0)
                SelectedLiveFlow = LiveFlows[0];
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load flows: {ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ApplyFlowFilterAsync()
    {
        CurrentPage = 1;
        await LoadFlowsPageAsync();
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (CurrentPage >= TotalPages) return;
        CurrentPage++;
        await LoadFlowsPageAsync();
    }

    [RelayCommand]
    private async Task PreviousPageAsync()
    {
        if (CurrentPage <= 1) return;
        CurrentPage--;
        await LoadFlowsPageAsync();
    }

    [RelayCommand]
    private void ToggleFlowDetailPanel() => IsFlowDetailOpen = !IsFlowDetailOpen;

    [RelayCommand]
    private async Task StartCaptureAsync()
    {
        if (IsCaptureActionBusy) return;
        IsCaptureActionBusy = true;
        ErrorMessage = null;
        try
        {
            CaptureStatus = await _api.StartCaptureAsync(SelectedInterface);
            StatusBannerMessage = CaptureStatus.StatusMessage ?? $"Capture started on {SelectedInterface}.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Start capture failed: {ex.Message}";
        }
        finally
        {
            IsCaptureActionBusy = false;
        }
    }

    [RelayCommand]
    private async Task StopCaptureAsync()
    {
        if (IsCaptureActionBusy) return;
        IsCaptureActionBusy = true;
        ErrorMessage = null;
        try
        {
            CaptureStatus = await _api.StopCaptureAsync();
            StatusBannerMessage = CaptureStatus.StatusMessage ?? "Capture stopped.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Stop capture failed: {ex.Message}";
        }
        finally
        {
            IsCaptureActionBusy = false;
        }
    }

    [RelayCommand]
    private void BrowsePcapFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select Offline PCAP File (offline_pcap_runner_v2.py workflow)",
            Filter = "Packet Capture Files (*.pcap;*.pcapng)|*.pcap;*.pcapng|All Files (*.*)|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            SelectedPcapFilePath = dialog.FileName;
        }
    }

    [RelayCommand]
    private async Task RunOfflinePcapAnalysisAsync()
    {
        if (IsPcapProcessing) return;

        var targetPath = string.IsNullOrWhiteSpace(SelectedPcapFilePath)
            ? "ctu_portscan_1_sample.pcapng"
            : SelectedPcapFilePath;

        IsPcapProcessing = true;
        PcapProgressPercent = 0;
        ErrorMessage = null;

        try
        {
            var progress = new Progress<int>(p => PcapProgressPercent = p);
            var result = await _api.AnalyzeOfflinePcapAsync(targetPath, progress);
            OfflineResult = result;

            OfflineFlows.Clear();
            foreach (var f in result.Flows) OfflineFlows.Add(f);
            SelectedOfflineFlow = OfflineFlows.FirstOrDefault();

            OfflineProtocolEvents.Clear();
            foreach (var ev in result.ProtocolEvents) OfflineProtocolEvents.Add(ev);

            StatusBannerMessage = $"Offline PCAP analysis complete: {result.CompletedFlows:N0} flows extracted (isolated from Live totals).";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Offline PCAP analysis failed: {ex.Message}";
        }
        finally
        {
            IsPcapProcessing = false;
        }
    }

    private void BuildTrafficChart(List<TrafficRatePoint> history)
    {
        RealtimeTrafficSeries =
        [
            new LineSeries<double>
            {
                Name = "Incoming",
                Values = history.Select(x => x.IncomingKbps).ToArray(),
                GeometrySize = 0,
                LineSmoothness = 0.25,
                Stroke = new SolidColorPaint(SKColor.Parse("#00D4FF")) { StrokeThickness = 2.4f },
                Fill = new LinearGradientPaint([SKColor.Parse("#4800D4FF"), SKColor.Parse("#0000D4FF")], new SKPoint(0.5f, 0f), new SKPoint(0.5f, 1f))
            },
            new LineSeries<double>
            {
                Name = "Outgoing",
                Values = history.Select(x => x.OutgoingKbps).ToArray(),
                GeometrySize = 0,
                LineSmoothness = 0.25,
                Stroke = new SolidColorPaint(SKColor.Parse("#00E676")) { StrokeThickness = 2.2f },
                Fill = new LinearGradientPaint([SKColor.Parse("#3800E676"), SKColor.Parse("#0000E676")], new SKPoint(0.5f, 0f), new SKPoint(0.5f, 1f))
            }
        ];

        TrafficXAxes =
        [
            new Axis
            {
                Labels = history.Select(x => x.TimeLabel).ToArray(),
                ForceStepToMin = true,
                MinStep = 1,
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#192744"))
            }
        ];

        TrafficYAxes =
        [
            new Axis
            {
                MinLimit = 0,
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#192744")),
                Labeler = v => $"{v:F0}K"
            }
        ];
    }

    private void BuildProtocolDonut(List<ProtocolDistributionItem> items)
    {
        var palette = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["TCP"] = "#00A3FF",
            ["UDP"] = "#00E676",
            ["ICMP"] = "#9D4EDD"
        };

        ProtocolDonutSeries = items.Select(item => (ISeries)new PieSeries<double>
        {
            Name = item.Protocol,
            Values = [item.Percentage],
            InnerRadius = 48,
            Fill = new SolidColorPaint(SKColor.Parse(palette.GetValueOrDefault(item.Protocol, "#FFC400")))
        }).ToArray();
    }
}
