using OrchidCavalry.Domain;
using OrchidCavalry.Services;
using OrchidCavalry.ViewModels;

namespace OrchidCavalry.Popups;

public partial class CharacterView : ContentPage
{
    public CharacterView()
    {
        InitializeComponent();
    }

    internal void LoadViewModel(Character character, Game game, IChoicePopupService choicePopupService)
    {
        this.BindingContext = new CharacterViewModel(character, game, choicePopupService, this.Navigation);
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}