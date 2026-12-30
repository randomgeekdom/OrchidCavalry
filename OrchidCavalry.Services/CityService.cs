using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Quests.FactionQuests;
using Rollbard.Library.Rollers.Interfaces;

namespace OrchidCavalry.Services
{
    public class CityService(IMunicipalityNameRoller nameRoller, IFactionRoller factionRoller, IBiomeRoller biomeRoller) : ICityService
    {
        private readonly IBiomeRoller biomeRoller = biomeRoller;
        private readonly IFactionRoller factionRoller = factionRoller;
        private readonly IMunicipalityNameRoller nameRoller = nameRoller;
        private readonly Random random = new();

        public async Task<City> GetUnthreatenedRandomCityAsync(Game game)
        {
            return await Task.Run(() =>
            {
                // Get a list of cities that are not part of a quest
                var cities = game.Cities.Where(x => !game.Quests.Select(x => x.CityName).Contains(x.Name)).ToList();

                var cityCount = cities.Count;
                var randomIndex = this.random.Next(cityCount + 2);
                if (randomIndex >= cityCount)
                {
                    var factions = game.Factions;
                    var factionCount = factions.Count;
                    var factionIndex = this.random.Next(factionCount + 2);

                    var faction = factionIndex >= factionCount ? game.AddFaction(factionRoller.Get()) : factions[factionIndex];

                    return this.FoundCity(game, faction.Id);
                }
                else
                {
                    return cities[randomIndex];
                }
            });
        }

        /// <summary>
        /// How many random cities a new game starts with, on top of the premade ones
        /// </summary>
        public const int StartingCityCount = 7;

        /// <summary>
        /// Found the random cities a new game starts with.  They are like cities founded during play, except that
        /// the factions the game starts with never rule them (they can still be among a city's other factions)
        /// </summary>
        public async Task SeedStartingCitiesAsync(Game game)
        {
            await Task.Run(() =>
            {
                var startingFactionIds = game.Factions.Select(x => x.Id).ToList();

                for (var i = 0; i < StartingCityCount; i++)
                {
                    var candidates = game.Factions.Where(x => !startingFactionIds.Contains(x.Id)).ToList();
                    var index = this.random.Next(candidates.Count + 2);
                    var ruler = index >= candidates.Count ? game.AddFaction(this.factionRoller.Get()) : candidates[index];

                    this.FoundCity(game, ruler.Id);
                }
            });
        }

        /// <summary>
        /// Found a new city: its ruler holds 90% and 10 other factions 1% each.
        /// The others are existing factions picked at random (any listed in <paramref name="requiredOtherFactionIds"/> first), with new ones generated if there aren't enough
        /// </summary>
        private City FoundCity(Game game, Guid rulingFactionId, IEnumerable<Guid>? requiredOtherFactionIds = null)
        {
            var others = (requiredOtherFactionIds ?? []).Where(x => x != rulingFactionId).Distinct().Take(City.FoundingOtherFactionCount).ToList();

            var candidates = game.Factions.Select(x => x.Id).Where(x => x != rulingFactionId && !others.Contains(x)).OrderBy(x => this.random.Next()).ToList();
            others.AddRange(candidates.Take(City.FoundingOtherFactionCount - others.Count));

            // Rolled names can repeat, so give up after enough attempts rather than loop forever
            for (var attempt = 0; attempt < 100 && others.Count < City.FoundingOtherFactionCount; attempt++)
            {
                others.Add(game.GetOrAddFactionByName(this.factionRoller.Get()));
                others = others.Distinct().Where(x => x != rulingFactionId).ToList();
            }

            // Quests find their city by its name, so no two cities can share one
            var name = this.nameRoller.Get();
            for (var attempt = 0; attempt < 100 && game.Cities.Any(x => x.Name == name); attempt++)
            {
                name = this.nameRoller.Get();
            }

            return game.AddNewCity(name, rulingFactionId, this.biomeRoller.Get(), others);
        }

        public async Task ReplaceDestroyedExpeditionCitiesAsync(Game game)
        {
            await Task.Run(() =>
            {
                var orphanedGroups = game.Quests.OfType<ArchaeologicalExpeditionQuest>()
                    .Where(x => !game.Cities.Any(y => y.Name == x.CityName))
                    .GroupBy(x => x.CityName)
                    .ToList();

                foreach (var orphaned in orphanedGroups)
                {
                    // The first expedition's sponsor rules the new city; any other sponsors are among its factions
                    var expeditions = orphaned.ToList();
                    var city = this.FoundCity(game, expeditions[0].SponsorFactionId, expeditions.Skip(1).Select(x => x.SponsorFactionId));

                    foreach (var expedition in expeditions)
                    {
                        expedition.MoveToCity(city.Name);
                    }
                }
            });
        }

        public async Task IncreasePopulationAsync(IEnumerable<City> cities)
        {
            await Task.Run(() =>
            {
                foreach (var city in cities)
                {
                    if (city.Population >= City.MaximumPopulation)
                    {
                        continue;
                    }

                    var growth = Math.Max((int)(city.Population * 0.00287671232), 1);
                    city.Population = Math.Min(city.Population + growth, City.MaximumPopulation);
                }
            });
        }
    }
}