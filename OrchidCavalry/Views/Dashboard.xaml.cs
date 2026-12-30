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
        this.StartQuestPulse();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        this.QuestButton.AbortAnimation(QuestPulseName);
        this.QuestButton.Opacity = 1;
    }

    private const string QuestPulseName = "QuestPulse";

    /// <summary>
    /// The quest button slowly fades out and back in for as long as a quest still needs mandatory characters
    /// </summary>
    private void StartQuestPulse()
    {
        void SetOpacity(double value) => this.QuestButton.Opacity = this.DashboardViewModel.DoQuestsNeedCharacters ? value : 1;

        new Animation
        {
            { 0, 0.5, new Animation(SetOpacity, 1, 0.6, Easing.SinInOut) },
            { 0.5, 1, new Animation(SetOpacity, 0.6, 1, Easing.SinInOut) }
        }.Commit(this.QuestButton, QuestPulseName, length: 1600, repeat: () => true);
    }
}