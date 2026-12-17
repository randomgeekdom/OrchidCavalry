using OrchidCavalry.Domain;
using OrchidCavalry.ViewModels;

namespace OrchidCavalry.Views;

public partial class CitiesView : ContentPage, IGameView
{
	public CitiesView()
	{
		InitializeComponent();
	}

    public void LoadGame(Game game)
    {
		this.BindingContext = new CitiesViewModel(game);
    }

    /// <summary>
    /// A landmark's popup: its name and description
    /// </summary>
    private async void OnLandmarkClicked(object sender, EventArgs e)
    {
        if (sender is BindableObject { BindingContext: LostLocation landmark })
        {
            await DisplayAlert(landmark.Name, landmark.Description, "Close");
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}