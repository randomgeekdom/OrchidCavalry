using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// The outpost where the Blast Legion resides and protects us from the Unreals.
    /// A premade city: marauders can never take it over and failed quests never destroy it.
    /// Its population losses are saved, and when it is wiped out new recruits arrive immediately.
    /// </summary>
    public static class PsychariumOutpost
    {
        public static readonly Guid CityId = new("c3f1a7d2-6b84-4e19-9a5f-0d2e8b7c4f61");
        public static readonly Guid BlastLegionId = new("4e9b2c6a-1d73-4f08-b5a2-7c8e3f0d9a14");

        public const string Name = "Psycharium Outpost";
        public const string Biome = "Jungle";
        public const int StartingPopulation = 25;
        public const string BlastLegionName = "Blast Legion";
        public const int BlastLegionStartingReputation = 100;
        public const int MinimumRecruits = 10;
        public const int MaximumRecruits = 30;

        public static bool IsOutpost(City city) => city.Id == CityId;

        public static Faction CreateBlastLegion() => new(BlastLegionName, BlastLegionStartingReputation) { Id = BlastLegionId };

        /// <summary>
        /// Adds the Blast Legion and the outpost to a new game
        /// </summary>
        public static void AddTo(Game game)
        {
            game.Factions.Add(CreateBlastLegion());
            game.Cities.Add(new City(Name, BlastLegionId, Biome) { Id = CityId, Population = StartingPopulation });
        }

        /// <summary>
        /// Saves a failed quest's population loss to the outpost.  If it is wiped out, 10 to 30 new recruits arrive immediately.
        /// </summary>
        /// <param name="attackerName">Who did the killing, e.g. the monster or marauder band</param>
        public static void ApplyFailStatePopulation(City city, int newPopulation, string attackerName, IDiceRoller diceRoller, List<string> returnText)
        {
            var populationKilled = city.Population - newPopulation;

            if (newPopulation <= 0)
            {
                city.Population = diceRoller.RollNumber(MinimumRecruits, MaximumRecruits);
                returnText.Add($"The {BlastLegionName} at {Name} was wiped out, but {city.Population} new recruits have arrived.");
            }
            else
            {
                city.Population = newPopulation;
                if (populationKilled > 0)
                {
                    returnText.Add($"The {attackerName} killed {populationKilled} of the {BlastLegionName} at {Name}.");
                }
            }
        }
    }
}
