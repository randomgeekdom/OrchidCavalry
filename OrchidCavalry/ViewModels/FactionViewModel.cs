using OrchidCavalry.Domain;

namespace OrchidCavalry.ViewModels
{
    public class FactionViewModel(Game game) : ViewModelBase
    {
        private readonly Game game = game;
        private Faction selectedFaction;

        public List<FactionRowViewModel> Factions => [.. game.Factions.OrderBy(x => x.Name).Select(x => new FactionRowViewModel(x))];

        /// <summary>
        /// The artifacts a faction holds, e.g. "holds The Thought Hat", or empty when it holds none
        /// </summary>
        public static string GetHoldsText(Faction faction) =>
            faction == null || faction.Artifacts.Count == 0 ? string.Empty : $"holds {string.Join(", ", faction.Artifacts.Select(x => x.Name))}";

        public Faction SelectedFaction
        {
            get => selectedFaction;
            set
            {
                selectedFaction = value;
                OnPropertyChanged(string.Empty);
            }
        }

        public int SelectedFactionReputation => this.SelectedFaction?.OrchidCavalryReputation ?? 0;
    }

    public class FactionRowViewModel(Faction faction)
    {
        public string Name => faction.Name;
        public int OrchidCavalryReputation => faction.OrchidCavalryReputation;
        public string HoldsText => FactionViewModel.GetHoldsText(faction);
        public bool HasArtifacts => faction.Artifacts.Count > 0;
    }
}