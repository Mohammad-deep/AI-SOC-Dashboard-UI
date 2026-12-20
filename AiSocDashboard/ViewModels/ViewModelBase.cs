using CommunityToolkit.Mvvm.ComponentModel;

namespace AiSocDashboard.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isDemoData = true;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusBannerMessage;

    public virtual Task InitializeAsync(string? contextId = null) => Task.CompletedTask;
}
