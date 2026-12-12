using OrchidCavalry.Domain;
using OrchidCavalry.Popups;
using OrchidCavalry.Services;
using OrchidCavalry.ViewModels;

namespace OrchidCavalry.Views;

public partial class Dashboard : ContentPage
{
    public Dashboard(DashboardViewModel dashboardViewModel)
    {
        InitializeComponent();
        this.BindingContext = dashboardViewModel;
        this.DashboardViewModel = dashboardViewModel;
        this.DashboardViewModel.SetNavigation(this.Navigation);
    }

    public DashboardViewModel DashboardViewModel { get; }

    /// <summary>
    /// Vehicles may have been moved on another page (a character's Inventory), so refresh on return
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();
        this.DashboardViewModel.NotifyAll();
    }
}