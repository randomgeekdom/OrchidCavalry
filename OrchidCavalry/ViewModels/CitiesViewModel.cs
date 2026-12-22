using OrchidCavalry.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrchidCavalry.ViewModels
{
    public class CitiesViewModel(Game game)
    {
        public string Title { get; } = "Cities";
        public Game Game { get; } = game;
        public IEnumerable<CityViewModel> Cities => this.Game.Cities.OrderBy(x => x.Name).Select(x => new CityViewModel(this.Game, x));
    }

    public class CityViewModel(Game game, City city)
    {
        public string Name => city.Name;
        public string Biome => city.Biome;
        public int Population => city.Population;

        /// <summary>
        /// The city's factions, highest control first, so the ruler (or co-rulers) are on top
        /// </summary>
        public IEnumerable<CityFactionViewModel> Factions
        {
            get
            {
                var rulers = city.GetRulerIds();
                return city.FactionControls
                    .OrderByDescending(x => x.Control)
                    .Select(x =>
                    {
                        var faction = game.Factions.FirstOrDefault(y => y.Id == x.FactionId);
                        return new CityFactionViewModel(
                            faction?.Name ?? "Unknown",
                            x.Control,
                            rulers.Contains(x.FactionId) ? (rulers.Count > 1 ? "(Co-Ruler)" : "(Ruler)") : string.Empty,
                            FactionViewModel.GetHoldsText(faction));
                    })
                    .ToList();
            }
        }

        public IEnumerable<LostLocation> Landmarks => city.Landmarks;
        public bool HasLandmarks => city.Landmarks.Count > 0;
    }

    public class CityFactionViewModel(string name, int control, string rulerLabel, string holdsText)
    {
        /// <summary>
        /// The artifacts the faction holds, e.g. "holds The Thought Hat", or empty
        /// </summary>
        public string HoldsText { get; } = holdsText;

        public string Name { get; } = name;
        public string ControlText { get; } = $"{control}%";
        public string RulerLabel { get; } = rulerLabel;
    }
}
