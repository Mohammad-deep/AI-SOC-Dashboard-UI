using System.Windows;
using System.Windows.Input;
using AiSocDashboard.ViewModels;

namespace AiSocDashboard;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void GlobalSearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is MainWindowViewModel vm)
        {
            vm.ExecuteGlobalSearchCommand.Execute(null);
        }
    }
}
