using System.Windows;
using System.Windows.Controls;

namespace AiSocDashboard.Controls;

public partial class DemoDataBanner : UserControl
{
    public static readonly DependencyProperty IsVisibleBannerProperty =
        DependencyProperty.Register(nameof(IsVisibleBanner), typeof(bool), typeof(DemoDataBanner), new PropertyMetadata(true));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(DemoDataBanner),
            new PropertyMetadata("Displaying simulated SOC telemetry for UI demonstration. Do not treat demo records as live production detections."));

    public bool IsVisibleBanner
    {
        get => (bool)GetValue(IsVisibleBannerProperty);
        set => SetValue(IsVisibleBannerProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public DemoDataBanner()
    {
        InitializeComponent();
    }
}
