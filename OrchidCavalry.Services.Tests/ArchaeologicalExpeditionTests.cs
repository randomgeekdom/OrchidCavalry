using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Quests.FactionQuests;

namespace OrchidCavalry.Services.Tests
{
    public class ArchaeologicalExpeditionTests
    {
        private static (Game game, City city, Faction ruler, Faction sponsor) ArrangeCity()
        {
            var game = new Game();
            var ruler = game.AddFaction("Ruler");
            ruler.OrchidCavalryReputation = 10;
            var sponsor = game.AddFaction("Sponsor");
            sponsor.OrchidCavalryReputation = 10;
            var city = game.AddNewCity("TestCity", ruler.Id, "Plain", [sponsor.Id]);
            return (game, city, ruler, sponsor);
        }

        private static ArchaeologicalExpeditionQuest AddExpedition(Game game, Faction sponsor, string cityName = "TestCity", Guid? lostLocationId = null)
        {
            var quest = new ArchaeologicalExpeditionQuest(sponsor.Id, sponsor.Name, lostLocationId ?? FixedLostLocations.DiamondRoadId, cityName);
            game.AddQuest(quest);
            return quest;
        }

        private static (Character first, Character second) AssignParty(Game game, ArchaeologicalExpeditionQuest quest)
        {
            var first = new Character("Hero", "One");
            first.UpdateCharacterSkillValue(Skill.Sense, 3);
            first.UpdateCharacterSkillValue(Skill.Brawn, 3);
            game.AddCharacter(first);
            var second = new Character("Hero", "Two");
            game.AddCharacter(second);

            quest.CharacterSlots[0].AssignCharacter(first);
            quest.CharacterSlots[1].AssignCharacter(second);
            quest.HasStarted = true;
            quest.ResolutionTime = 0;
            return (first, second);
        }

        [Fact]
        public void NewExpedition_HasTheDesignedSetup()
        {
            var (game, _, _, sponsor) = ArrangeCity();
            var quest = AddExpedition(game, sponsor);

            Assert.Equal("Archaeological Expedition", quest.Title);
            Assert.Equal("Sponsor is sponsoring an archaeological expedition near TestCity.", quest.Description);
            Assert.Equal(4, quest.Expiration);
            Assert.Equal(4, quest.ResolutionTime);
            Assert.Equal(2, quest.GetRequiredNumberOfCharacters());
            Assert.Equal(4, quest.GetMaxNumberOfCharacters());
        }

        [Fact]
        public async Task CavalrySuccess_AddsLandmark_SponsorGainsReputationAndControl_RulerGainsNothing()
        {
            var (game, city, ruler, sponsor) = ArrangeCity();
            var quest = AddExpedition(game, sponsor);
            var (first, _) = AssignParty(game, quest);
            // Sense, then Brawn
            var dice = new FakeDiceRoller(DieResult.Success, DieResult.Success);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains("The expedition has uncovered an ancient landmark: The Diamond Road.", result);
            Assert.Contains("Discoverer of The Diamond Road", first.Titles);
            Assert.Single(city.Landmarks, x => x.Id == FixedLostLocations.DiamondRoadId);
            Assert.Equal(15, sponsor.OrchidCavalryReputation);
            Assert.Equal(10, ruler.OrchidCavalryReputation);
            Assert.Equal(6, city.GetControl(sponsor.Id));
            Assert.Equal(85, city.GetControl(ruler.Id));
            Assert.Single(game.GetFindableLostLocations(), x => x.Id == FixedLostLocations.ElefantineStreetsId);
        }

        [Fact]
        public void ElefantineStreets_HasTheDesignedSetup()
        {
            var streets = FixedLostLocations.Create(FixedLostLocations.ElefantineStreetsId);

            Assert.Equal("The Elefantine Streets", streets.Name);
            Assert.Equal("Streets made of the ivory of giant prehistoric elephants.", streets.Description);
            Assert.Equal(Skill.Willpower, streets.FindSkill);
            Assert.Equal(10, streets.ReputationBoost);
            Assert.Equal(6, streets.ControlBoost);
        }

        [Fact]
        public async Task ElefantineStreets_CavalrySuccessWithWillpower_SponsorGainsTenReputationAndSixControl()
        {
            var (game, city, ruler, sponsor) = ArrangeCity();
            var quest = AddExpedition(game, sponsor, lostLocationId: FixedLostLocations.ElefantineStreetsId);
            var (first, _) = AssignParty(game, quest);
            first.UpdateCharacterSkillValue(Skill.Brawn, 0);
            first.UpdateCharacterSkillValue(Skill.Willpower, 3);
            // Sense, then Willpower
            var dice = new FakeDiceRoller(DieResult.Success, DieResult.Success);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains("The expedition has uncovered an ancient landmark: The Elefantine Streets.", result);
            Assert.Contains("Discoverer of The Elefantine Streets", first.Titles);
            Assert.Single(city.Landmarks, x => x.Id == FixedLostLocations.ElefantineStreetsId);
            Assert.Equal(20, sponsor.OrchidCavalryReputation);
            Assert.Equal(10, ruler.OrchidCavalryReputation);
            Assert.Equal(7, city.GetControl(sponsor.Id));
            Assert.Equal(84, city.GetControl(ruler.Id));
            Assert.Single(game.GetFindableLostLocations(), x => x.Id == FixedLostLocations.DiamondRoadId);
        }

        [Fact]
        public async Task SponsorPushedOutOfTheCity_RejoinsWithItsControl()
        {
            var (game, city, ruler, sponsor) = ArrangeCity();
            var quest = AddExpedition(game, sponsor);
            AssignParty(game, quest);
            city.GainControl(ruler.Id, 1, new FakeDiceRoller());
            Assert.Equal(0, city.GetControl(sponsor.Id));

            await quest.EvaluateQuestAsync(game, new FakeDiceRoller(DieResult.Success, DieResult.Success));

            // The ruler held 91% after pushing the sponsor out
            Assert.Equal(5, city.GetControl(sponsor.Id));
            Assert.Equal(86, city.GetControl(ruler.Id));
        }

        [Fact]
        public async Task PartyLost_PlainFailure_SponsorLosesFailStateReputation_FindStaysFindable()
        {
            var (game, city, ruler, sponsor) = ArrangeCity();
            var quest = AddExpedition(game, sponsor);
            AssignParty(game, quest);
            // Both die in the Sense stage: two Catastrophes cost the sponsor 2 reputation
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Catastrophe);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(ArchaeologicalExpeditionQuest.FailureText, result);
            Assert.Equal(8, sponsor.OrchidCavalryReputation);
            Assert.Equal(10, ruler.OrchidCavalryReputation);
            Assert.Empty(city.Landmarks);
            Assert.DoesNotContain(quest, game.Quests);
            Assert.Equal(2, game.GetFindableLostLocations().Count);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Unattended_CoinFlipDecides_WithNoAlertAndNoReputation(bool coin)
        {
            var (game, city, _, sponsor) = ArrangeCity();
            var quest = AddExpedition(game, sponsor);
            quest.Expiration = 1;
            var dice = new FakeDiceRoller();
            dice.CoinFlips.Enqueue(coin);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Null(result);
            Assert.Equal(10, sponsor.OrchidCavalryReputation);
            Assert.DoesNotContain(quest, game.Quests);
            Assert.Equal(coin, city.Landmarks.Count == 1);
            Assert.Equal(coin ? 6 : 1, city.GetControl(sponsor.Id));
            Assert.Equal(coin ? 1 : 2, game.GetFindableLostLocations().Count);
        }

        [Fact]
        public void ActiveExpedition_TakesItsFindOutOfTheFindables()
        {
            var (game, _, _, sponsor) = ArrangeCity();
            Assert.Equal(2, game.GetFindableLostLocations().Count);

            AddExpedition(game, sponsor);
            Assert.Single(game.GetFindableLostLocations(), x => x.Id == FixedLostLocations.ElefantineStreetsId);

            AddExpedition(game, sponsor, lostLocationId: FixedLostLocations.ElefantineStreetsId);

            Assert.Empty(game.GetFindableLostLocations());
            Assert.Null(CreateQuestService(new FakeDiceRoller()).CreateArchaeologicalExpedition(game));
        }

        [Fact]
        public void CreateExpedition_CitiesWithFewestLandmarksCountDouble_SponsorFromTheCity()
        {
            var game = new Game();
            var faction = game.AddFaction("Locals");
            var withLandmark = game.AddNewCity("WithLandmark", faction.Id, "Plain");
            withLandmark.Landmarks.Add(new LostLocation(Guid.NewGuid(), "Old Thing", "Old.", Skill.Brawn, 0, 0));
            game.AddNewCity("Bare", faction.Id, "Plain");
            // Weighted cities: [WithLandmark, Bare, Bare]
            var dice = new FakeDiceRoller();
            dice.Numbers.Enqueue(0);
            dice.Numbers.Enqueue(2);
            dice.Numbers.Enqueue(0);

            var quest = CreateQuestService(dice).CreateArchaeologicalExpedition(game)!;

            Assert.Equal("Bare", quest.CityName);
            Assert.Equal(faction.Id, quest.SponsorFactionId);
            Assert.Equal(FixedLostLocations.DiamondRoadId, quest.LostLocationId);
        }

        [Fact]
        public void CreateExpedition_CanSeekTheElefantineStreets()
        {
            var (game, _, _, _) = ArrangeCity();
            var dice = new FakeDiceRoller();
            dice.Numbers.Enqueue(1);
            dice.Numbers.Enqueue(0);
            dice.Numbers.Enqueue(0);

            var quest = CreateQuestService(dice).CreateArchaeologicalExpedition(game)!;

            Assert.Equal(FixedLostLocations.ElefantineStreetsId, quest.LostLocationId);
        }

        [Fact]
        public async Task DestroyedCity_NewCityFounded_RuledBySponsor_ExpeditionMoves()
        {
            var (game, _, _, sponsor) = ArrangeCity();
            var quest = AddExpedition(game, sponsor);
            game.RemoveCityByName("TestCity");
            var service = new CityService(new FakeMunicipalityNameRoller(), new FakeFactionRoller(), new FakeBiomeRoller());

            await service.ReplaceDestroyedExpeditionCitiesAsync(game);

            var city = game.GetCityByName(quest.CityName);
            Assert.Equal("NewCity1", city.Name);
            Assert.Equal(90, city.GetControl(sponsor.Id));
            Assert.Equal(10, city.FactionControls.Count(x => x.Control == 1));
            Assert.Equal("Sponsor is sponsoring an archaeological expedition near NewCity1.", quest.Description);
        }

        private static QuestService CreateQuestService(FakeDiceRoller dice) =>
            new(null!, new NoOpCityService(), dice, null!, new FakeFactionRoller(), null!);
    }
}
