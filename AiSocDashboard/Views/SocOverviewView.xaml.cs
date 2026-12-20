using System.Windows.Controls;
using System.Windows.Input;
using AiSocDashboard.Models;
using AiSocDashboard.ViewModels;

namespace AiSocDashboard.Views;

public partial class SocOverviewView : UserControl
{
    public SocOverviewView()
    {
        InitializeComponent();
    }

    private void RecentAlertsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (sender is DataGrid { SelectedItem: SecurityAlert alert } && DataContext is SocOverviewViewModel vm)
        {
            vm.OpenAlertIncidentCommand.Execute(alert);
        }
    }
}
