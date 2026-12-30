using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Services.Tests
{
    public class CityServiceTests
    {
        [Fact]
        public async Task GetUnthreatenedRandomCityAsync_NeverReturnsAThreatenedCity()
        {
            var game = new Game();
            var faction = game.AddFaction("TestFaction");
            var threatenedCity = game.AddNewCity("ThreatenedCity", faction.Id, "Plain");
            game.AddNewCity("SafeCityOne", faction.Id, "Plain");
            game.AddNewCity("SafeCityTwo", faction.Id, "Plain");
            game.AddQuest(MonsterQuest.Create("Goblin", threatenedCity.Name));

            var service = CreateCityService();

            for (var i = 0; i < 100; i++)
            {
                var city = await service.GetUnthreatenedRandomCityAsync(game);

                Assert.NotEqual(threatenedCity.Name, city.Name);
                Assert.DoesNotContain(city.Name, game.Quests.Select(x => x.CityName));
            }
        }

        [Fact]
        public async Task GetUnthreatenedRandomCityAsync_UsesTheOnlyUnthreatenedCity()
        {
            var game = new Game();
            var faction = game.AddFaction("TestFaction");
            var city = game.AddNewCity("OnlyCity", faction.Id, "Plain");

            var service = CreateCityService();

            var returnedCityNames = new List<string>();
            for (var i = 0; i < 50; i++)
            {
                returnedCityNames.Add((await service.GetUnthreatenedRandomCityAsync(game)).Name);
            }

            Assert.Contains(city.Name, returnedCityNames);
        }

        [Fact]
        public async Task GetUnthreatenedRandomCityAsync_ReusesTheOnlyFactionWhenInventingCities()
        {
            var game = new Game();
            game.AddFaction("OnlyFaction");

            var service = CreateCityService();

            // No cities exist, so every call invents one and rolls for its faction.
            for (var i = 0; i < 50; i++)
            {
                var city = await service.GetUnthreatenedRandomCityAsync(game);

                Assert.Contains(game.Factions, x => x.Id == Assert.Single(city.GetRulerIds()));
            }

            Assert.True(game.Factions.Count < 51, $"A new faction was added for every city ({game.Factions.Count} factions).");
        }

        [Fact]
        public async Task SeedStartingCitiesAsync_Adds7CitiesNotRuledByTheStartingFactions()
        {
            for (var i = 0; i < 50; i++)
            {
                var game = new Game(new Character("Test", "Orchid"));
                var startingFactionIds = game.Factions.Select(x => x.Id).ToList();

                await CreateCityService().SeedStartingCitiesAsync(game);

                var seeded = game.Cities.Where(x => x.Id != PsychariumOutpost.CityId).ToList();
                Assert.Equal(7, seeded.Count);
                Assert.Equal(8, game.Cities.Count);
                Assert.All(seeded, city =>
                {
                    Assert.DoesNotContain(Assert.Single(city.GetRulerIds()), startingFactionIds);
                    Assert.Equal(11, city.FactionControls.Count);
                    Assert.Equal(100, city.FactionControls.Sum(x => x.Control));
                });
                Assert.Equal(0, game.GetScore());
            }
        }

        [Theory]
        [InlineData(25, 26)]
        [InlineData(500, 501)]
        [InlineData(1000, 1002)]
        [InlineData(100_000, 100_287)]
        public async Task IncreasePopulationAsync_GrowsByRateWithMinimumOfOne(int startingPopulation, int expectedPopulation)
        {
            var city = new City("GrowingCity", Guid.NewGuid(), "Plain") { Population = startingPopulation };

            await CreateCityService().IncreasePopulationAsync([city]);

            Assert.Equal(expectedPopulation, city.Population);
        }

        [Theory]
        [InlineData(City.MaximumPopulation - 1)]
        [InlineData(City.MaximumPopulation)]
        public async Task IncreasePopulationAsync_NeverExceedsTheCap(int startingPopulation)
        {
            var city = new City("CappedCity", Guid.NewGuid(), "Plain") { Population = startingPopulation };

            await CreateCityService().IncreasePopulationAsync([city]);

            Assert.Equal(City.MaximumPopulation, city.Population);
        }

        [Fact]
        public async Task NextTurn_GrowsEveryCityIncludingPsychariumOutpostWithoutAlerts()
        {
            var commander = new Character("Commander", "Test");
            commander.MakeCommander();
            var game = new Game(commander);
            var faction = game.AddFaction("TestFaction");
            var city = game.AddNewCity("GrowingCity", faction.Id, "Plain");
            city.Population = 500;

            // Seed enough characters that recruitment doesn't add an alert.
            for (var i = 0; i < 8; i++)
            {
                game.AddCharacter(new Character($"Member{i}", "Test"));
            }

            var outpost = game.Cities.Single(x => x.Id == PsychariumOutpost.CityId);
            var alertCount = game.Alerts.Count;

            var service = new GameplayService(new StubCharacterService(), new DiceRoller(), new NoOpQuestService(), CreateCityService());
            await service.NextTurnAsync(game);

            Assert.Equal(501, city.Population);
            Assert.Equal(PsychariumOutpost.StartingPopulation + 1, outpost.Population);
            Assert.Equal(alertCount, game.Alerts.Count);
        }

        private static CityService CreateCityService()
        {
            return new CityService(new FakeMunicipalityNameRoller(), new FakeFactionRoller(), new FakeBiomeRoller());
        }
    }
}
