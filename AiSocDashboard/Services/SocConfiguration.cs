using System.IO;
using System.Text.Json;

namespace AiSocDashboard.Services;

public sealed class SocConfiguration
{
    public string ApiBaseUrl { get; set; } = "http://127.0.0.1:8000";
    public string SignalRHubUrl { get; set; } = "http://127.0.0.1:8000/hubs/telemetry";
    public bool UseDemoMode { get; set; } = false;
    public bool FallbackToDemoWhenOffline { get; set; } = true;
    public int HttpTimeoutSeconds { get; set; } = 5;
    public int PollingIntervalSeconds { get; set; } = 5;
    public string AnalystName { get; set; } = "Alex Mercer (SOC Tier-2)";
    public string AnalystInitials { get; set; } = "A";

    public event EventHandler<bool>? DemoModeChanged;

    public void SetDemoMode(bool useDemo)
    {
        if (UseDemoMode == useDemo) return;
        UseDemoMode = useDemo;
        DemoModeChanged?.Invoke(this, useDemo);
    }

    public static SocConfiguration LoadFromAppSettings()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(path))
                return new SocConfiguration();

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("SocDashboard", out var section))
            {
                var loaded = JsonSerializer.Deserialize<SocConfiguration>(section.GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (loaded is not null)
                    return loaded;
            }
        }
        catch
        {
            // Fall back to safe defaults if appsettings.json is malformed
        }

        return new SocConfiguration();
    }
}
