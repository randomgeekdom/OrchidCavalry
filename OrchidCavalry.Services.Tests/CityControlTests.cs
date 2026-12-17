using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;

namespace OrchidCavalry.Services.Tests
{
    public class CityControlTests
    {
        private static (Game game, City city, Faction ruler, List<Faction> others) ArrangeFoundedCity()
        {
            var game = new Game();
            var ruler = game.AddFaction("Ruler");
            var others = Enumerable.Range(1, 10).Select(x => game.AddFaction($"Other{x}")).ToList();
            var city = game.AddNewCity("TestCity", ruler.Id, "Plain", others.Select(x => x.Id));
            city.Population = 500;
            return (game, city, ruler, others);
        }

        [Fact]
        public void AddNewCity_WithOtherFactions_RulerHas90AndEachOther1()
        {
            var (_, city, ruler, others) = ArrangeFoundedCity();

            Assert.Equal(90, city.GetControl(ruler.Id));
            Assert.All(others, x => Assert.Equal(1, city.GetControl(x.Id)));
            Assert.Equal(100, city.FactionControls.Sum(x => x.Control));
            Assert.Equal([ruler.Id], city.GetRulerIds());
        }

        [Fact]
        public void GainControl_TakesPointsFromOthersAndRemovesFactionsAtZero()
        {
            var (_, city, ruler, others) = ArrangeFoundedCity();

            var gained = city.GainControl(ruler.Id, 5, new FakeDiceRoller());

            Assert.Equal(5, gained);
            Assert.Equal(95, city.GetControl(ruler.Id));
            Assert.Equal(6, city.FactionControls.Count);
            Assert.Equal(100, city.FactionControls.Sum(x => x.Control));
            Assert.DoesNotContain(city.FactionControls, x => x.Control == 0);
        }

        [Fact]
        public void GainControl_AtFullControl_GainsNothing()
        {
            var city = new City("TestCity", Guid.NewGuid(), "Plain");
            var ruler = city.GetRulerIds().Single();

            Assert.Equal(0, city.GainControl(ruler, 5, new FakeDiceRoller()));
            Assert.Equal(100, city.GetControl(ruler));
        }

        [Fact]
        public void GainControl_NearFullControl_TakesTheRemainder()
        {
            var (_, city, ruler, _) = ArrangeFoundedCity();
            city.GainControl(ruler.Id, 7, new FakeDiceRoller());

            var gained = city.GainControl(ruler.Id, 5, new FakeDiceRoller());

            Assert.Equal(3, gained);
            Assert.Equal(100, city.GetControl(ruler.Id));
            Assert.Single(city.FactionControls);
        }

        [Fact]
        public void GainControl_FactionNotInCity_JoinsIt()
        {
            var (_, city, _, _) = ArrangeFoundedCity();
            var newcomer = Guid.NewGuid();

            city.GainControl(newcomer, 5, new FakeDiceRoller());

            Assert.Equal(5, city.GetControl(newcomer));
        }

        [Fact]
        public void TiedFactions_AreCoRulers_AndOneIsPickedAtRandom()
        {
            var city = new City("TestCity", Guid.NewGuid(), "Plain");
            var first = city.FactionControls[0];
            first.Control = 45;
            var second = new FactionControl(Guid.NewGuid(), 45);
            city.FactionControls.Add(second);
            city.FactionControls.Add(new FactionControl(Guid.NewGuid(), 10));

            Assert.Equal([first.FactionId, second.FactionId], city.GetRulerIds());

            var dice = new FakeDiceRoller();
            dice.Numbers.Enqueue(1);
            Assert.Equal(second.FactionId, city.GetRandomRulerId(dice));
        }

        [Fact]
        public async Task QuestWin_WithCoRulers_OnlyOneCoRulerGainsReputation()
        {
            var game = new Game();
            var first = game.AddFaction("First");
            var second = game.AddFaction("Second");
            var city = game.AddNewCity("TestCity", first.Id, "Plain");
            city.FactionControls[0].Control = 50;
            city.FactionControls.Add(new FactionControl(second.Id, 50));

            var hero = new Character("Hero", "One");
            hero.UpdateCharacterSkillValue(Skill.Melee, 3);
            game.AddCharacter(hero);
            var quest = MonsterQuest.Create("Goblin", "TestCity");
            quest.HasStarted = true;
            quest.ResolutionTime = 0;
            game.AddQuest(quest);
            quest.CharacterSlots[0].AssignCharacter(hero);

            var dice = new FakeDiceRoller(DieResult.Success);
            dice.Numbers.Enqueue(1);
            await quest.EvaluateQuestAsync(game, dice);

            Assert.Equal(0, first.OrchidCavalryReputation);
            Assert.Equal(1, second.OrchidCavalryReputation);
        }

        [Fact]
        public async Task MarauderTakeover_BandTakesRolledShareFromOtherFactions()
        {
            var (game, city, ruler, others) = ArrangeFoundedCity();
            var dice = new FakeDiceRoller(DieResult.Catastrophe);
            dice.Numbers.Enqueue(60);

            await MarauderQuest.Create("Red Riders", "Bold Leader", "TestCity").EvaluateFailStateAsync(game, dice);

            var band = game.Factions.Single(x => x.Name == "Red Riders");
            Assert.Equal(60, city.GetControl(band.Id));
            Assert.Equal([band.Id], city.GetRulerIds());
            Assert.Equal(100, city.FactionControls.Sum(x => x.Control));
            Assert.DoesNotContain(city.FactionControls, x => x.Control == 0);
        }

        [Fact]
        public async Task CityService_NewCity_HasRulerAt90AndTenOthersAt1()
        {
            var game = new Game();
            game.AddFaction("OnlyFaction");
            var service = new CityService(new FakeMunicipalityNameRoller(), new FakeFactionRoller(), new FakeBiomeRoller());

            var city = await service.GetUnthreatenedRandomCityAsync(game);

            Assert.Equal(11, city.FactionControls.Count);
            Assert.Equal(90, city.GetControl(city.GetRulerIds().Single()));
            Assert.Equal(10, city.FactionControls.Count(x => x.Control == 1));
            Assert.All(city.FactionControls, x => Assert.Contains(game.Factions, y => y.Id == x.FactionId));
        }
    }
}
