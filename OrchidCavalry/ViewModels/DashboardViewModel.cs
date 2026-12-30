using OrchidCavalry.Domain;
using System.Windows.Input;
using OrchidCavalry.Services;
using CommunityToolkit.Mvvm.Input;
using OrchidCavalry.Domain.Quests;
using System.Runtime.CompilerServices;
using MvvmHelpers.Commands;
using OrchidCavalry.Views;

namespace OrchidCavalry.ViewModels
{
    public class DashboardViewModel : ViewModelBase
    {
        private readonly IAlertService alertService;
        private readonly ICharacterPopupService characterPopupService;
        private readonly IChoicePopupService choicePopupService;
        private readonly IGameplayService gameplayService;
        private readonly IGameSaver gameSaver;
        private readonly IGameViewPopupService gameViewPopupService;
        private readonly IQuestPopupService questPopupService;
        private Game game;
        private INavigation navigation;

        public DashboardViewModel(IGameplayService gameplayService, IAlertService alertService, ICharacterPopupService characterPopupService, IQuestPopupService questPopupService, IChoicePopupService choicePopupService, IGameSaver gameSaver, IGameViewPopupService gameViewPopupService)
        {
            this.gameplayService = gameplayService;
            this.alertService = alertService;
            this.characterPopupService = characterPopupService;
            this.questPopupService = questPopupService;
            this.choicePopupService = choicePopupService;
            this.gameSaver = gameSaver;
            this.gameViewPopupService = gameViewPopupService;
            this.EndTurnCommand = new AsyncRelayCommand(this.NextTurnAsync);
            this.ShowCharacterPopupCommand = new AsyncRelayCommand<Domain.Character>(x => this.ShowCharacterPopupAsync(x));
            this.ShowQuestPopupCommand = new AsyncRelayCommand(this.ShowQuestPopupAsync);
            this.ShowFactionPopupCommand = new AsyncRelayCommand(() => gameViewPopupService.ShowPopupAsync<FactionView>(this.game, this.navigation));
            this.ShowCitiesPopupCommand = new AsyncRelayCommand(() => gameViewPopupService.ShowPopupAsync<CitiesView>(this.game, this.navigation));
            this.GiveCavalryVehicleCommand = new AsyncRelayCommand<InventoryItemViewModel>(this.GiveCavalryVehicleAsync);

        }

        /// <summary>
        /// Whether any quest still needs mandatory characters
        /// </summary>
        public bool DoQuestsNeedCharacters => this.game?.Quests?.Any(x => x.NeedsMandatoryCharacters()) == true;

        public bool AreQuestsAvailable => (game?.Quests?.Count ?? 0) > 0;

        /// <summary>
        /// Every member of the Orchid Cavalry, highest rank first.  Each opens the member's character page
        /// </summary>
        public IEnumerable<Character> Members =>
            this.Game?.Characters.OrderByDescending(x => x.GetRankOrder()).ThenBy(x => x.GetName()).ToList() ?? [];

        /// <summary>
        /// The vehicles the Cavalry holds with no pilot
        /// </summary>
        public IEnumerable<InventoryItemViewModel> CavalryVehicles =>
            this.Game?.CavalryVehicles.Select(x => new InventoryItemViewModel(x.Name, x.Description, x, true)).ToList() ?? [];

        public bool HasCavalryVehicles => this.Game?.CavalryVehicles.Count > 0;

        public bool HasNoCavalryVehicles => !this.HasCavalryVehicles;

        /// <summary>
        /// Give a vehicle from the Cavalry's inventory to a character
        /// </summary>
        public AsyncRelayCommand<InventoryItemViewModel> GiveCavalryVehicleCommand { get; }

        public Character Commander => this.Game?.Commander;

        public string CommanderName => $"{this.Game?.Commander?.GetName()}";

        public bool EnableNextTurn { get; set; } = true;

        public ICommand EndTurnCommand { get; set; }

        public string EndTurnText
        {
            get
            {
                if (this.game?.Alerts.Any() == true)
                {
                    return $"Alerts ({game.Alerts.Count})";
                }
                else { return "Next Turn →"; }
            }
        }

        public Game Game
        {
            get => this.game;
            set
            {
                this.game = value;
                this.NotifyAll();
            }
        }

        public string QuestButtonText => $"Quest Available: {GetAvailableQuests()?.Count()}";

        public int QuestsCompletedScore => this.Game?.GetSuccessfulQuestCount() ?? 0;

        public int ReputationScore => this.Game?.GetTotalFactionReputation() ?? 0;

        public int Score => this.Game?.GetScore() ?? 0;

        public string ScoreBreakdownText
        {
            get
            {
                if (this.Game == null)
                {
                    return string.Empty;
                }

                return $"Score: {this.Score}  (Quests: {this.QuestsCompletedScore} · Reputation: {this.ReputationScore} · Victories: {this.VictoriesScore} · Turns: {this.TurnsSurvived})";
            }
        }

        public int TurnsSurvived => this.Game?.TurnCount ?? 0;

        public int VictoriesScore => this.Game?.GetTotalVictories() ?? 0;

        public ICommand ShowCharacterPopupCommand { get; }

        public AsyncRelayCommand ShowQuestPopupCommand { get; }
        public AsyncRelayCommand ShowFactionPopupCommand { get; }
        public AsyncRelayCommand ShowCitiesPopupCommand { get; }

        public void LoadGame(Game game)
        {
            this.Game = game;
        }

        public async Task NextTurnAsync()
        {
            this.EnableNextTurn = false;
            OnPropertyChanged(string.Empty);

            if (this.game.Alerts.Any())
            {
                var alert = this.game.Alerts[0];
                await this.alertService.DisplayAlertAsync(alert.Message, alert.Header);
                this.game.Alerts.Remove(alert);
            }
            else
            {
                await this.gameplayService.NextTurnAsync(game);
            }

            await this.gameSaver.SaveGameAsync(game);

            this.EnableNextTurn = true;
            OnPropertyChanged(string.Empty);
        }

        public void SetNavigation(INavigation navigation)
        {
            this.navigation = navigation;
        }

        public async Task ShowCharacterPopupAsync(Character character)
        {
            await this.characterPopupService.ShowCharacterAsync(new CharacterPopupModel { Character = character, Game = this.game, Navigation = this.navigation });
        }

        private IEnumerable<Quest> GetAvailableQuests() => this.game?.Quests;

        private async Task GiveCavalryVehicleAsync(InventoryItemViewModel item)
        {
            if (item?.Vehicle == null)
            {
                return;
            }

            var recipients = this.game.Characters
                .Where(this.game.CanCharacterMoveVehicles)
                .ToDictionary(x => x.Id, y => y.GetNameAndRank());

            await this.choicePopupService.ShowAsync(new Choice($"Give {item.Vehicle.Name} to", recipients), id =>
            {
                this.game.GiveVehicle(item.Vehicle, this.game.Characters.First(x => x.Id == id));
                this.NotifyAll();
            }, this.navigation);
        }

        private async Task ShowQuestPopupAsync()
        {
            await this.questPopupService.ShowPopupAsync(this.game, this.navigation);
            OnPropertyChanged(string.Empty);
        }
    }
}