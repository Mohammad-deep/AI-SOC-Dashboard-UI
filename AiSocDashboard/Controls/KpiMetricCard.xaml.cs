using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace AiSocDashboard.Controls;

public partial class KpiMetricCard : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(KpiMetricCard), new PropertyMetadata("Metric"));

    public static readonly DependencyProperty ValueTextProperty =
        DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(KpiMetricCard), new PropertyMetadata("0"));

    public static readonly DependencyProperty DeltaTextProperty =
        DependencyProperty.Register(nameof(DeltaText), typeof(string), typeof(KpiMetricCard), new PropertyMetadata("+0.0%"));

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(KpiMetricCard), new PropertyMetadata(""));

    public static readonly DependencyProperty AccentBrushProperty =
        DependencyProperty.Register(nameof(AccentBrush), typeof(Brush), typeof(KpiMetricCard),
            new PropertyMetadata(CreateFrozenBrush(0x00, 0xD4, 0xFF)));

    public static readonly DependencyProperty BorderGlowBrushProperty =
        DependencyProperty.Register(nameof(BorderGlowBrush), typeof(Brush), typeof(KpiMetricCard),
            new PropertyMetadata(CreateRimBrush(Color.FromRgb(0x1E, 0x6F, 0xD9))));

    public static readonly DependencyProperty IconBackgroundProperty =
        DependencyProperty.Register(nameof(IconBackground), typeof(Brush), typeof(KpiMetricCard),
            new PropertyMetadata(CreateFrozenAlphaBrush(0x25, 0x00, 0xA3, 0xFF)));

    public static readonly DependencyProperty DeltaBrushProperty =
        DependencyProperty.Register(nameof(DeltaBrush), typeof(Brush), typeof(KpiMetricCard),
            new PropertyMetadata(CreateFrozenBrush(0x00, 0xE6, 0x76)));

    public static readonly DependencyProperty GlowColorProperty =
        DependencyProperty.Register(nameof(GlowColor), typeof(Color), typeof(KpiMetricCard),
            new PropertyMetadata(Color.FromRgb(0x00, 0xD4, 0xFF), OnGlowColorChanged));

    public static readonly DependencyProperty AmbientGlowBrushProperty =
        DependencyProperty.Register(nameof(AmbientGlowBrush), typeof(Brush), typeof(KpiMetricCard),
            new PropertyMetadata(CreateAmbientGlowBrush(Color.FromRgb(0x00, 0xD4, 0xFF))));

    public static readonly DependencyProperty IconGlowEffectProperty =
        DependencyProperty.Register(nameof(IconGlowEffect), typeof(Effect), typeof(KpiMetricCard),
            new PropertyMetadata(CreateGlowEffect(Color.FromRgb(0x00, 0xD4, 0xFF), 10, 0.72)));

    public static readonly DependencyProperty SparklineGlowEffectProperty =
        DependencyProperty.Register(nameof(SparklineGlowEffect), typeof(Effect), typeof(KpiMetricCard),
            new PropertyMetadata(CreateGlowEffect(Color.FromRgb(0x00, 0xD4, 0xFF), 8, 0.78)));

    public static readonly DependencyProperty CardBackgroundProperty =
        DependencyProperty.Register(nameof(CardBackground), typeof(Brush), typeof(KpiMetricCard),
            new PropertyMetadata(CreateFrozenBrush(0x0A, 0x13, 0x26)));

    public static readonly DependencyProperty SparklineAreaBrushProperty =
        DependencyProperty.Register(nameof(SparklineAreaBrush), typeof(Brush), typeof(KpiMetricCard),
            new PropertyMetadata(CreateAreaBrush(Color.FromRgb(0x00, 0xD4, 0xFF))));

    public static readonly DependencyProperty IconGeometryProperty =
        DependencyProperty.Register(nameof(IconGeometry), typeof(Geometry), typeof(KpiMetricCard), new PropertyMetadata(null));

    public static readonly DependencyProperty SparklinePointsProperty =
        DependencyProperty.Register(nameof(SparklinePoints), typeof(PointCollection), typeof(KpiMetricCard),
            new PropertyMetadata(CreateDefaultSparkline()));

    public static readonly DependencyProperty SparklineAreaPointsProperty =
        DependencyProperty.Register(nameof(SparklineAreaPoints), typeof(PointCollection), typeof(KpiMetricCard),
            new PropertyMetadata(CreateDefaultSparklineArea()));

    public static readonly DependencyProperty ClickCommandProperty =
        DependencyProperty.Register(nameof(ClickCommand), typeof(ICommand), typeof(KpiMetricCard), new PropertyMetadata(null));

    public static readonly DependencyProperty ClickParameterProperty =
        DependencyProperty.Register(nameof(ClickParameter), typeof(object), typeof(KpiMetricCard), new PropertyMetadata(null));

    private static void OnGlowColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is KpiMetricCard card && e.NewValue is Color color)
        {
            card.AmbientGlowBrush = CreateAmbientGlowBrush(color);
            card.IconGlowEffect = CreateGlowEffect(color, 10, 0.75);
            card.SparklineGlowEffect = CreateGlowEffect(color, 8, 0.80);
            card.SparklineAreaBrush = CreateAreaBrush(color);
            card.BorderGlowBrush = CreateRimBrush(color);
        }
    }

    private static SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush CreateFrozenAlphaBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush CreateRimBrush(Color color)
    {
        var brush = new LinearGradientBrush(
            new GradientStopCollection
            {
                new(Color.FromArgb(0xB8, color.R, color.G, color.B), 0.0),
                new(Color.FromArgb(0x55, color.R, color.G, color.B), 0.55),
                new(Color.FromArgb(0x2A, 0x15, 0x1E, 0x36), 1.0)
            },
            new Point(0, 0),
            new Point(1, 1));
        brush.Freeze();
        return brush;
    }

    private static RadialGradientBrush CreateAmbientGlowBrush(Color color)
    {
        var brush = new RadialGradientBrush(color, Color.FromArgb(0x00, color.R, color.G, color.B))
        {
            Center = new Point(0.85, 0.85),
            GradientOrigin = new Point(0.85, 0.85),
            RadiusX = 0.9,
            RadiusY = 0.9
        };
        brush.Freeze();
        return brush;
    }

    private static LinearGradientBrush CreateAreaBrush(Color color)
    {
        var brush = new LinearGradientBrush(
            Color.FromArgb(0x45, color.R, color.G, color.B),
            Color.FromArgb(0x00, color.R, color.G, color.B),
            new Point(0.5, 0),
            new Point(0.5, 1));
        brush.Freeze();
        return brush;
    }

    private static DropShadowEffect CreateGlowEffect(Color color, double blurRadius, double opacity)
    {
        var effect = new DropShadowEffect
        {
            Color = color,
            BlurRadius = blurRadius,
            ShadowDepth = 0,
            Opacity = opacity,
            RenderingBias = RenderingBias.Performance
        };
        effect.Freeze();
        return effect;
    }

    private static PointCollection CreateDefaultSparkline()
    {
        var pts = new PointCollection
        {
            new Point(2, 34), new Point(14, 30), new Point(24, 32), new Point(36, 22),
            new Point(46, 25), new Point(58, 17), new Point(68, 21), new Point(80, 11),
            new Point(89, 14), new Point(98, 4)
        };
        pts.Freeze();
        return pts;
    }

    private static PointCollection CreateDefaultSparklineArea()
    {
        var pts = new PointCollection
        {
            new Point(2, 38), new Point(2, 34), new Point(14, 30), new Point(24, 32),
            new Point(36, 22), new Point(46, 25), new Point(58, 17), new Point(68, 21),
            new Point(80, 11), new Point(89, 14), new Point(98, 4), new Point(98, 38)
        };
        pts.Freeze();
        return pts;
    }

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string ValueText { get => (string)GetValue(ValueTextProperty); set => SetValue(ValueTextProperty, value); }
    public string DeltaText { get => (string)GetValue(DeltaTextProperty); set => SetValue(DeltaTextProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public Brush AccentBrush { get => (Brush)GetValue(AccentBrushProperty); set => SetValue(AccentBrushProperty, value); }
    public Brush BorderGlowBrush { get => (Brush)GetValue(BorderGlowBrushProperty); set => SetValue(BorderGlowBrushProperty, value); }
    public Brush IconBackground { get => (Brush)GetValue(IconBackgroundProperty); set => SetValue(IconBackgroundProperty, value); }
    public Brush DeltaBrush { get => (Brush)GetValue(DeltaBrushProperty); set => SetValue(DeltaBrushProperty, value); }
    public Color GlowColor { get => (Color)GetValue(GlowColorProperty); set => SetValue(GlowColorProperty, value); }
    public Brush AmbientGlowBrush { get => (Brush)GetValue(AmbientGlowBrushProperty); set => SetValue(AmbientGlowBrushProperty, value); }
    public Effect IconGlowEffect { get => (Effect)GetValue(IconGlowEffectProperty); set => SetValue(IconGlowEffectProperty, value); }
    public Effect SparklineGlowEffect { get => (Effect)GetValue(SparklineGlowEffectProperty); set => SetValue(SparklineGlowEffectProperty, value); }
    public Brush CardBackground { get => (Brush)GetValue(CardBackgroundProperty); set => SetValue(CardBackgroundProperty, value); }
    public Brush SparklineAreaBrush { get => (Brush)GetValue(SparklineAreaBrushProperty); set => SetValue(SparklineAreaBrushProperty, value); }
    public Geometry? IconGeometry { get => (Geometry?)GetValue(IconGeometryProperty); set => SetValue(IconGeometryProperty, value); }
    public PointCollection SparklinePoints { get => (PointCollection)GetValue(SparklinePointsProperty); set => SetValue(SparklinePointsProperty, value); }
    public PointCollection SparklineAreaPoints { get => (PointCollection)GetValue(SparklineAreaPointsProperty); set => SetValue(SparklineAreaPointsProperty, value); }
    public ICommand? ClickCommand { get => (ICommand?)GetValue(ClickCommandProperty); set => SetValue(ClickCommandProperty, value); }
    public object? ClickParameter { get => GetValue(ClickParameterProperty); set => SetValue(ClickParameterProperty, value); }

    public KpiMetricCard()
    {
        InitializeComponent();
    }
}
