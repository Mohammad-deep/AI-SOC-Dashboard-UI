using System.Collections.ObjectModel;
using System.Windows;
using AiSocDashboard.Models;
using AiSocDashboard.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace AiSocDashboard.ViewModels;

public sealed partial class AiAnalysisViewModel : ViewModelBase
{
    private readonly ISocApiService _api;

    [ObservableProperty] private AiAnalysisResult? _selectedResult;
    [ObservableProperty] private AiStatisticsSnapshot _statistics = new();

    [ObservableProperty] private ISeries[] _detectionHistorySeries = [];
    [ObservableProperty] private Axis[] _historyXAxes = [];
    [ObservableProperty] private Axis[] _historyYAxes = [];

    public ObservableCollection<AiAnalysisResult> AiResults { get; } = [];
    public ObservableCollection<string> SupportedAttackClasses { get; } = [];
    public ObservableCollection<CtuValidationReferenceRow> CtuValidationRows { get; } = [];

    public AiAnalysisViewModel(ISocApiService api)
    {
        _api = api;
    }

    public override async Task InitializeAsync(string? contextId = null)
    {
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (IsLoading) return;
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var results = await _api.GetAiResultsAsync();
            var stats = await _api.GetAiStatisticsAsync();
            var ctuRows = _api.GetCtuValidationReference();

            var dispatcher = Application.Current?.Dispatcher;
            void UpdateUi()
            {
                IsDemoData = _api.IsUsingDemoData || results.Any(r => r.IsDemoData);
                Statistics = stats;

                AiResults.Clear();
                foreach (var r in results) AiResults.Add(r);

                SupportedAttackClasses.Clear();
                foreach (var cls in stats.SupportedAttackClasses) SupportedAttackClasses.Add(cls);

                CtuValidationRows.Clear();
                foreach (var row in ctuRows) CtuValidationRows.Add(row);

                if (SelectedResult is null || !AiResults.Any(r => r.ResultId == SelectedResult.ResultId))
                    SelectedResult = AiResults.FirstOrDefault();

                if (stats.History.Count > 0)
                    BuildDetectionHistoryChart(stats.History);
            }

            if (dispatcher is null || dispatcher.CheckAccess()) UpdateUi();
            else await dispatcher.InvokeAsync(UpdateUi);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Failed to load AI analysis telemetry: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void BuildDetectionHistoryChart(List<DetectionHistoryPoint> history)
    {
        DetectionHistorySeries =
        [
            new LineSeries<double>
            {
                Name = "AI Detections",
                Values = history.Select(p => (double)p.AiDetections).ToArray(),
                GeometrySize = 6,
                LineSmoothness = 0.6,
                Stroke = new SolidColorPaint(SKColor.Parse("#9D4EDD")) { StrokeThickness = 2.8f },
                Fill = new LinearGradientPaint(
                    [SKColor.Parse("#449D4EDD"), SKColor.Parse("#009D4EDD")],
                    new SKPoint(0.5f, 0f), new SKPoint(0.5f, 1f))
            },
            new LineSeries<double>
            {
                Name = "Rule Detections",
                Values = history.Select(p => (double)p.RuleDetections).ToArray(),
                GeometrySize = 6,
                LineSmoothness = 0.6,
                Stroke = new SolidColorPaint(SKColor.Parse("#00F0FF")) { StrokeThickness = 2.5f },
                Fill = new LinearGradientPaint(
                    [SKColor.Parse("#3000F0FF"), SKColor.Parse("#0000F0FF")],
                    new SKPoint(0.5f, 0f), new SKPoint(0.5f, 1f))
            }
        ];

        HistoryXAxes =
        [
            new Axis
            {
                Labels = history.Select(p => p.TimeLabel).ToArray(),
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#192744"))
            }
        ];

        HistoryYAxes =
        [
            new Axis
            {
                MinLimit = 0,
                LabelsPaint = new SolidColorPaint(SKColor.Parse("#94A3B8")),
                TextSize = 11,
                SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#192744"))
            }
        ];
    }
}
