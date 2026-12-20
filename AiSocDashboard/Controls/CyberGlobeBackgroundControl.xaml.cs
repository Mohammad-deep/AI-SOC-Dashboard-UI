using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace AiSocDashboard.Controls;

public partial class CyberGlobeBackgroundControl : UserControl
{
    private static readonly DrawingImage CachedContinentMatrix = BuildContinentDotMatrix();
    private Storyboard? _ambientStoryboard;
    private bool _storyboardStarted;

    public CyberGlobeBackgroundControl()
    {
        InitializeComponent();
        ContinentMatrixImage.Source = CachedContinentMatrix;
        _ambientStoryboard = TryFindResource("GlobeAmbientStoryboard") as Storyboard;

        Loaded += OnLoaded;
        IsVisibleChanged += OnIsVisibleChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsVisible && _ambientStoryboard is not null && !_storyboardStarted)
        {
            _ambientStoryboard.Begin(this, isControllable: true);
            _storyboardStarted = true;
        }
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_ambientStoryboard is null) return;

        if (IsVisible)
        {
            if (!_storyboardStarted)
            {
                _ambientStoryboard.Begin(this, isControllable: true);
                _storyboardStarted = true;
            }
            else
            {
                _ambientStoryboard.Resume(this);
            }
        }
        else if (_storyboardStarted)
        {
            _ambientStoryboard.Pause(this);
        }
    }

    /// <summary>
    /// Renders an ultra-detailed, seamlessly tileable (520x260) dotted landmass matrix (Europe, Africa,
    /// Asia, Americas, Australia) with white-cyan hotspot cores into a frozen DrawingImage (0% CPU at runtime).
    /// </summary>
    private static DrawingImage BuildContinentDotMatrix()
    {
        const double tileWidth = 260.0;
        const double height = 260.0;
        const double step = 3.8;

        var cyanGeo = new GeometryGroup();
        var brightWhiteGeo = new GeometryGroup();
        var deepGlowGeo = new GeometryGroup();

        for (double y = 14; y < height - 14; y += step)
        {
            double v = y / height;
            for (double x = 0; x < tileWidth; x += step)
            {
                double u = x / tileWidth;
                int density = EvaluateLandmassDensity(u, v);
                if (density <= 0) continue;

                int hash = ((int)(x * 41) ^ (int)(y * 89)) & 0xF;
                if (density == 1 && hash < 4) continue;

                double radius = density >= 3 ? 1.25 : (density == 2 ? 1.05 : 0.85);
                var target = (density >= 3 && hash >= 9)
                    ? brightWhiteGeo
                    : (density >= 2 ? cyanGeo : deepGlowGeo);

                target.Children.Add(new EllipseGeometry(new Point(x, y), radius, radius));
                target.Children.Add(new EllipseGeometry(new Point(x + tileWidth, y), radius, radius));
            }
        }

        // Major glowing white-cyan telemetry node hotspots on continents
        (double u, double v)[] hotspots =
        [
            (0.22, 0.30), (0.28, 0.36), (0.51, 0.28), (0.55, 0.33),
            (0.65, 0.32), (0.74, 0.38), (0.81, 0.45), (0.53, 0.54),
            (0.32, 0.64), (0.84, 0.72)
        ];

        var haloGeo = new GeometryGroup();
        foreach (var (hu, hv) in hotspots)
        {
            double hx = hu * tileWidth;
            double hy = hv * height;
            haloGeo.Children.Add(new EllipseGeometry(new Point(hx, hy), 4.2, 4.2));
            haloGeo.Children.Add(new EllipseGeometry(new Point(hx + tileWidth, hy), 4.2, 4.2));
            brightWhiteGeo.Children.Add(new EllipseGeometry(new Point(hx, hy), 1.9, 1.9));
            brightWhiteGeo.Children.Add(new EllipseGeometry(new Point(hx + tileWidth, hy), 1.9, 1.9));
        }

        cyanGeo.Freeze();
        brightWhiteGeo.Freeze();
        deepGlowGeo.Freeze();
        haloGeo.Freeze();

        var deepBrush = new SolidColorBrush(Color.FromArgb(0xA8, 0x00, 0xB4, 0xFF));
        var cyanBrush = new SolidColorBrush(Color.FromArgb(0xE8, 0x38, 0xBD, 0xF8));
        var haloBrush = new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0xF0, 0xFF));
        var whiteBrush = new SolidColorBrush(Color.FromArgb(0xFA, 0xFF, 0xFF, 0xFF));
        deepBrush.Freeze();
        cyanBrush.Freeze();
        haloBrush.Freeze();
        whiteBrush.Freeze();

        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, tileWidth * 2, height))));
        group.Children.Add(new GeometryDrawing(deepBrush, null, deepGlowGeo));
        group.Children.Add(new GeometryDrawing(cyanBrush, null, cyanGeo));
        group.Children.Add(new GeometryDrawing(haloBrush, null, haloGeo));
        group.Children.Add(new GeometryDrawing(whiteBrush, null, brightWhiteGeo));
        group.Freeze();

        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static int EvaluateLandmassDensity(double u, double v)
    {
        double score = 0;

        // North America (sculpted silhouette)
        score = Math.Max(score, EllipticRegion(u, v, 0.19, 0.28, 0.11, 0.11));
        score = Math.Max(score, EllipticRegion(u, v, 0.25, 0.36, 0.08, 0.09));
        score = Math.Max(score, EllipticRegion(u, v, 0.27, 0.45, 0.04, 0.05));
        // Greenland
        score = Math.Max(score, EllipticRegion(u, v, 0.39, 0.16, 0.045, 0.055));
        // South America
        score = Math.Max(score, EllipticRegion(u, v, 0.32, 0.62, 0.065, 0.12));
        score = Math.Max(score, EllipticRegion(u, v, 0.30, 0.74, 0.038, 0.09));
        // Europe
        score = Math.Max(score, EllipticRegion(u, v, 0.53, 0.27, 0.09, 0.085));
        score = Math.Max(score, EllipticRegion(u, v, 0.48, 0.33, 0.045, 0.05));
        // Africa
        score = Math.Max(score, EllipticRegion(u, v, 0.54, 0.48, 0.09, 0.11));
        score = Math.Max(score, EllipticRegion(u, v, 0.56, 0.63, 0.055, 0.11));
        // Eurasia / Asia
        score = Math.Max(score, EllipticRegion(u, v, 0.71, 0.30, 0.16, 0.12));
        score = Math.Max(score, EllipticRegion(u, v, 0.77, 0.43, 0.11, 0.09));
        score = Math.Max(score, EllipticRegion(u, v, 0.68, 0.44, 0.06, 0.08));
        // Australia
        score = Math.Max(score, EllipticRegion(u, v, 0.84, 0.72, 0.065, 0.07));

        if (score >= 0.52) return 3;
        if (score >= 0.22) return 2;
        if (score > 0.0) return 1;
        return 0;
    }

    private static double EllipticRegion(double u, double v, double cu, double cv, double ru, double rv)
    {
        double du = (u - cu) / ru;
        double dv = (v - cv) / rv;
        double d2 = du * du + dv * dv;
        return d2 >= 1.0 ? 0.0 : (1.0 - d2);
    }
}
