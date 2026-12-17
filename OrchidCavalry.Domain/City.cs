using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// A municipality is a town, city, village
    /// </summary>
    public class City : Entity
    {
        /// <summary>
        /// The most people any municipality can hold.  Population growth stops here.
        /// </summary>
        public const int MaximumPopulation = 20_000_000;

        /// <summary>
        /// The ruler's control of a newly founded city that also holds other factions
        /// </summary>
        public const int FoundingRulerControl = 90;

        /// <summary>
        /// Each other faction's control of a newly founded city
        /// </summary>
        public const int FoundingOtherFactionControl = 1;

        /// <summary>
        /// How many other factions a newly founded city holds besides its ruler
        /// </summary>
        public const int FoundingOtherFactionCount = 10;

        private readonly Random random = new();

        /// <summary>
        /// Public constructor for loading JSON
        /// </summary>
        public City()
        {
            this.Name = string.Empty;
            this.Biome = string.Empty;
        }

        /// <summary>
        /// A city whose ruler holds all of its control
        /// </summary>
        public City(string name, Guid rulingFactionId, string biome)
        {
            this.Name = name;
            this.Population = this.random.Next(200, 1000);
            this.Biome = biome;
            this.FactionControls.Add(new FactionControl(rulingFactionId, 100));
        }

        public string Biome { get; set; }

        /// <summary>
        /// The Name of the municipality
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// The current population
        /// </summary>
        public int Population { get; set; }

        /// <summary>
        /// The factions in the city and how much of it each controls (in percent).  The ruler is the faction with the most control
        /// </summary>
        public List<FactionControl> FactionControls { get; set; } = [];

        /// <summary>
        /// Lost locations that have been found near the city
        /// </summary>
        public List<LostLocation> Landmarks { get; set; } = [];

        /// <summary>
        /// The factions tied for the most control.  More than one means they are co-rulers
        /// </summary>
        public List<Guid> GetRulerIds()
        {
            if (this.FactionControls.Count == 0)
            {
                return [];
            }

            var highest = this.FactionControls.Max(x => x.Control);
            return this.FactionControls.Where(x => x.Control == highest).Select(x => x.FactionId).ToList();
        }

        /// <summary>
        /// The ruler, or one co-ruler picked at random when several are tied
        /// </summary>
        public Guid GetRandomRulerId(IDiceRoller diceRoller)
        {
            var rulers = this.GetRulerIds();
            return rulers.Count == 1 ? rulers[0] : rulers[diceRoller.RollNumber(0, rulers.Count - 1)];
        }

        public bool IsRuler(Guid factionId) => this.GetRulerIds().Contains(factionId);

        public int GetControl(Guid factionId) => this.FactionControls.FirstOrDefault(x => x.FactionId == factionId)?.Control ?? 0;

        /// <summary>
        /// The faction gains control one point at a time, each point taken from a random other faction that still has control.
        /// It stops early when no other faction has control left.  A faction left at 0% is removed from the city;
        /// a faction not in the city joins it.
        /// </summary>
        /// <returns>The control actually gained</returns>
        public int GainControl(Guid factionId, int points, IDiceRoller diceRoller)
        {
            var gainer = this.FactionControls.FirstOrDefault(x => x.FactionId == factionId);
            if (gainer == null)
            {
                gainer = new FactionControl(factionId, 0);
                this.FactionControls.Add(gainer);
            }

            var gained = 0;
            for (var i = 0; i < points; i++)
            {
                var donors = this.FactionControls.Where(x => x != gainer && x.Control > 0).ToList();
                if (donors.Count == 0)
                {
                    break;
                }

                var donor = donors[diceRoller.RollNumber(0, donors.Count - 1)];
                donor.Control--;
                gainer.Control++;
                gained++;
            }

            this.FactionControls.RemoveAll(x => x.Control <= 0);
            return gained;
        }
    }
}
