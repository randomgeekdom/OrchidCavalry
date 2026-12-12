using CommunityToolkit.Mvvm.Input;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Services;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace OrchidCavalry.ViewModels
{
    public class QuestViewModel : ViewModelBase
    {
        private readonly IChoicePopupService choicePopupService;
        private readonly INavigation navigation;
        private Quest quest;

        public QuestViewModel(Game game, IChoicePopupService choicePopupService, INavigation navigation)
        {
            this.choicePopupService = choicePopupService;
            this.navigation = navigation;
            this.Game = game;
            this.quest = game.Quests.First();

            this.ChooseCharacterCommand = new AsyncRelayCommand<QuestCharacterSlot>(this.ChooseCharacterAsync, _ => this.CanAssignCharacters);
        }

        public ObservableCollection<QuestCharacterSlot> CharacterSlots => new(this.Quest?.CharacterSlots ?? []);

        public AsyncRelayCommand<QuestCharacterSlot> ChooseCharacterCommand { get; }

        public Game Game { get; }

        public Quest Quest
        {
            get => quest; set
            {
                quest = value;
                this.OnPropertyChanged(nameof(Quest));
                this.OnPropertyChanged(nameof(Text));
                this.OnPropertyChanged(nameof(CharacterSlots));
                this.OnPropertyChanged(nameof(TimerText));
                this.OnPropertyChanged(nameof(CanAssignCharacters));
                this.ChooseCharacterCommand?.NotifyCanExecuteChanged();
            }
        }

        /// <summary>
        /// Characters can only be swapped in and out during prep, before the quest starts
        /// </summary>
        public bool CanAssignCharacters => !this.Quest.HasStarted;

        /// <summary>
        /// "Starts in N turns" during prep, then "Resolves in N turns" once the quest has started
        /// </summary>
        public string TimerText => this.Quest.HasStarted
            ? $"Resolves in {FormatTurns(this.Quest.ResolutionTime)}"
            : $"Starts in {FormatTurns(this.Quest.Expiration)}";

        private static string FormatTurns(int turns) => turns == 1 ? "1 turn" : $"{turns} turns";

        public IEnumerable<Quest> Quests => this.Game?.Quests?.OrderBy(x => x.Title).ToList() ?? [];
        public ChoiceOptionViewModel SelectedOption { get; set; }

        public string Text => this.Quest.Description;

        public async Task ChooseCharacterAsync(QuestCharacterSlot questCharacterSlot)
        {
            if (!this.CanAssignCharacters)
            {
                return;
            }

            var choice = new Choice("Please Select a character", this.Game.Characters.Where(x => !x.IsDeployed).ToDictionary(x => x.Id, y => y.GetNameAndRank()));

            await this.choicePopupService.ShowAsync(choice, x =>
            {
                var character = this.Game.Characters.First(c => c.Id == x);
                this.Quest.AssignCharacter(questCharacterSlot, character);
                this.OnPropertyChanged(nameof(Quest));
                this.OnPropertyChanged(nameof(Text));
                this.OnPropertyChanged(nameof(CharacterSlots));
            }, this.navigation);
        }
    }
}