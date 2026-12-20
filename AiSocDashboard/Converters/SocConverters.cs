using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using AiSocDashboard.Models;

namespace AiSocDashboard.Converters;

public sealed class SeverityToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush CriticalBrush = Freeze(0xFF, 0x17, 0x44);
    private static readonly SolidColorBrush HighBrush = Freeze(0xFF, 0x6D, 0x00);
    private static readonly SolidColorBrush MediumBrush = Freeze(0xFF, 0xC4, 0x00);
    private static readonly SolidColorBrush LowBrush = Freeze(0x29, 0x79, 0xFF);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is AlertSeverity severity
            ? severity switch
            {
                AlertSeverity.Critical => CriticalBrush,
                AlertSeverity.High => HighBrush,
                AlertSeverity.Medium => MediumBrush,
                AlertSeverity.Low => LowBrush,
                _ => LowBrush
            }
            : LowBrush;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class SeverityToBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush CriticalBg = Freeze(0x35, 0xFF, 0x17, 0x44);
    private static readonly SolidColorBrush HighBg = Freeze(0x35, 0xFF, 0x6D, 0x00);
    private static readonly SolidColorBrush MediumBg = Freeze(0x35, 0xFF, 0xC4, 0x00);
    private static readonly SolidColorBrush LowBg = Freeze(0x35, 0x00, 0x91, 0xEA);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is AlertSeverity severity
            ? severity switch
            {
                AlertSeverity.Critical => CriticalBg,
                AlertSeverity.High => HighBg,
                AlertSeverity.Medium => MediumBg,
                AlertSeverity.Low => LowBg,
                _ => LowBg
            }
            : LowBg;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush Freeze(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class AlertStatusToBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush NewBg = Freeze(0x35, 0xFF, 0x17, 0x44);
    private static readonly SolidColorBrush InvestigatingBg = Freeze(0x35, 0x00, 0x91, 0xEA);
    private static readonly SolidColorBrush ResolvedBg = Freeze(0x35, 0x00, 0xE6, 0x76);
    private static readonly SolidColorBrush FalsePositiveBg = Freeze(0x35, 0x94, 0xA3, 0xB8);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is AlertStatus status
            ? status switch
            {
                AlertStatus.New => NewBg,
                AlertStatus.Investigating => InvestigatingBg,
                AlertStatus.Resolved => ResolvedBg,
                AlertStatus.FalsePositive => FalsePositiveBg,
                _ => FalsePositiveBg
            }
            : FalsePositiveBg;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush Freeze(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class ModuleStatusToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Green = Freeze(0x00, 0xE6, 0x76);
    private static readonly SolidColorBrush Cyan = Freeze(0x00, 0xD4, 0xFF);
    private static readonly SolidColorBrush Amber = Freeze(0xFF, 0xC4, 0x00);
    private static readonly SolidColorBrush Purple = Freeze(0x9D, 0x4E, 0xDD);
    private static readonly SolidColorBrush Muted = Freeze(0x94, 0xA3, 0xB8);
    private static readonly SolidColorBrush Red = Freeze(0xFF, 0x17, 0x44);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is ModuleOperationalStatus status
            ? status switch
            {
                ModuleOperationalStatus.Operational => Green,
                ModuleOperationalStatus.Connected => Cyan,
                ModuleOperationalStatus.InProgress => Amber,
                ModuleOperationalStatus.Planned => Purple,
                ModuleOperationalStatus.Disconnected => Muted,
                ModuleOperationalStatus.Error => Red,
                _ => Muted
            }
            : Muted;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class AlertStatusToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush NewBrush = Freeze(0xFF, 0x17, 0x44);
    private static readonly SolidColorBrush InvestigatingBrush = Freeze(0x00, 0xA3, 0xFF);
    private static readonly SolidColorBrush ResolvedBrush = Freeze(0x00, 0xE6, 0x76);
    private static readonly SolidColorBrush FalsePositiveBrush = Freeze(0x94, 0xA3, 0xB8);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is AlertStatus status
            ? status switch
            {
                AlertStatus.New => NewBrush,
                AlertStatus.Investigating => InvestigatingBrush,
                AlertStatus.Resolved => ResolvedBrush,
                AlertStatus.FalsePositive => FalsePositiveBrush,
                _ => FalsePositiveBrush
            }
            : FalsePositiveBrush;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class CaptureStateToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Running = Freeze(0x00, 0xE6, 0x76);
    private static readonly SolidColorBrush Stopped = Freeze(0xFF, 0xC4, 0x00);
    private static readonly SolidColorBrush Error = Freeze(0xFF, 0x17, 0x44);
    private static readonly SolidColorBrush Disconnected = Freeze(0x94, 0xA3, 0xB8);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is CaptureState state
            ? state switch
            {
                CaptureState.Running => Running,
                CaptureState.Stopped => Stopped,
                CaptureState.Error => Error,
                _ => Disconnected
            }
            : Disconnected;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class AgreementToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Agree = Freeze(0x00, 0xE6, 0x76);
    private static readonly SolidColorBrush Disagree = Freeze(0xFF, 0xC4, 0x00);
    private static readonly SolidColorBrush Partial = Freeze(0x00, 0xA3, 0xFF);
    private static readonly SolidColorBrush None = Freeze(0x94, 0xA3, 0xB8);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is AiAgreementState state
            ? state switch
            {
                AiAgreementState.Agreement => Agree,
                AiAgreementState.Disagreement => Disagree,
                AiAgreementState.Partial => Partial,
                _ => None
            }
            : None;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is bool b && b;
        if (parameter is string p && p.Equals("Invert", StringComparison.OrdinalIgnoreCase))
            flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class NotNullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hasValue = value is string s ? !string.IsNullOrWhiteSpace(s) : value is not null;
        if (parameter is string p && p.Equals("Invert", StringComparison.OrdinalIgnoreCase))
            hasValue = !hasValue;
        return hasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class NullableToDisplayConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return "Not Available";
        var str = value.ToString();
        return string.IsNullOrWhiteSpace(str) ? "Not Available" : str;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class BooleanToHealthBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush Healthy = Freeze(0x00, 0xE6, 0x76);
    private static readonly SolidColorBrush Warning = Freeze(0xFF, 0xC4, 0x00);

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b && b ? Healthy : Warning;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;

    private static SolidColorBrush Freeze(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}

public sealed class EnumEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || parameter is null) return false;
        return string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

public sealed class StringEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.OrdinalIgnoreCase);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}

/// <summary>
/// Converts a 0-100 score into a crisp clockwise circular arc PathGeometry (center 72,72; radius 56)
/// so the Security Posture ring renders with exact 15px stroke thickness and rounded line caps.
/// </summary>
public sealed class ScoreToArcGeometryConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        double pct = value is double d ? Math.Clamp(d, 0.0, 99.6) : 98.0;
        const double cx = 72.0;
        const double cy = 72.0;
        const double r = 56.0;

        double sweepDegrees = pct / 100.0 * 360.0;
        double startRad = -Math.PI / 2.0;
        double endRad = startRad + sweepDegrees * Math.PI / 180.0;

        var startPoint = new Point(cx + r * Math.Cos(startRad), cy + r * Math.Sin(startRad));
        var endPoint = new Point(cx + r * Math.Cos(endRad), cy + r * Math.Sin(endRad));

        var figure = new PathFigure { StartPoint = startPoint, IsClosed = false };
        figure.Segments.Add(new ArcSegment
        {
            Point = endPoint,
            Size = new Size(r, r),
            IsLargeArc = sweepDegrees > 180.0,
            SweepDirection = SweepDirection.Clockwise
        });

        var geo = new PathGeometry([figure]);
        geo.Freeze();
        return geo;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
