using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;
using OrchidCavalry.Domain;
using OrchidCavalry.Services;
using Rollbard.Library.Rollers.Interfaces;

namespace OrchidCavalry.Services.Tests
{
    internal class FakeDiceRoller : IDiceRoller
    {
        private readonly Queue<DieResult> results;

        public FakeDiceRoller(params DieResult[] results)
        {
            this.results = new Queue<DieResult>(results);
        }

        public List<DieResult> Rolled { get; } = [];

        /// <summary>
        /// The skill value (modifier) each Roll was made with, in order
        /// </summary>
        public List<int> Modifiers { get; } = [];

        /// <summary>
        /// Results for FlipCoin, in order.  Defaults to true once exhausted.
        /// </summary>
        public Queue<bool> CoinFlips { get; } = new();

        public bool FlipCoin() => CoinFlips.Count > 0 ? CoinFlips.Dequeue() : true;

        /// <summary>
        /// Results for RollNumber, in order.  Defaults to min once exhausted.
        /// </summary>
        public Queue<int> Numbers { get; } = new();

        public int RollNumber(int min, int max) => Numbers.Count > 0 ? Numbers.Dequeue() : min;

        public DieResult Roll(int modifier = 0, bool isDebilitated = false, bool isEnhanced = false)
        {
            var result = results.Count > 0 ? results.Dequeue() : DieResult.Fail;
            Rolled.Add(result);
            Modifiers.Add(modifier);
            return result;
        }
    }

    internal class NoOpQuestService : IQuestService
    {
        public Task GenerateQuestsAsync(Game game) => Task.CompletedTask;
    }

    internal class NoOpCityService : ICityService
    {
        public Task<City> GetUnthreatenedRandomCityAsync(Game game) => throw new NotSupportedException();

        public Task SeedStartingCitiesAsync(Game game) => Task.CompletedTask;

        public Task IncreasePopulationAsync(IEnumerable<City> cities) => Task.CompletedTask;

        public Task ReplaceDestroyedExpeditionCitiesAsync(Game game) => Task.CompletedTask;
    }

    internal class StubCharacterService : ICharacterService
    {
        public Character GenerateCharacter() => new Character("Conscript", "Test");

        public Character CreateStartingCommander(string firstName) => new Character(firstName, "Orchid");
    }

    internal class FakeMunicipalityNameRoller : IMunicipalityNameRoller
    {
        private int count;

        public string Get() => $"NewCity{++count}";
    }

    internal class FakeFactionRoller : IFactionRoller
    {
        private int count;

        public string Get() => $"NewFaction{++count}";
    }

    internal class FakeBiomeRoller : IBiomeRoller
    {
        public string Get() => "Plain";
    }
}