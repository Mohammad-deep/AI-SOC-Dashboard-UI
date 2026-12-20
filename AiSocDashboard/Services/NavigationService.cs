using AiSocDashboard.Models;

namespace AiSocDashboard.Services;

public sealed class NavigationRequestEventArgs : EventArgs
{
    public SocPage TargetPage { get; init; }
    public string? ContextId { get; init; }
}

public interface INavigationService
{
    SocPage CurrentPage { get; }
    event EventHandler<NavigationRequestEventArgs>? NavigationRequested;
    void NavigateTo(SocPage page, string? contextId = null);
}

public sealed class NavigationService : INavigationService
{
    public SocPage CurrentPage { get; private set; } = SocPage.Overview;

    public event EventHandler<NavigationRequestEventArgs>? NavigationRequested;

    public void NavigateTo(SocPage page, string? contextId = null)
    {
        CurrentPage = page;
        NavigationRequested?.Invoke(this, new NavigationRequestEventArgs
        {
            TargetPage = page,
            ContextId = contextId
        });
    }
}
