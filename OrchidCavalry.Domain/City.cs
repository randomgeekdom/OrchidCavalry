using OrchidCavalry.Domain;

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

        private readonly Random random = new();

        public City(string name, Guid rulingFactionId, string biome)
        {
            this.Name = name;
            this.RulingFactionId = rulingFactionId;
            this.Population = this.random.Next(200, 1000);
            this.Biome = biome;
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
        /// The Ruling
        /// </summary>
        public Guid RulingFactionId { get; set; }
    }
}