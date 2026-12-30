using Newtonsoft.Json;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Quests.Unique;
using OrchidCavalry.Domain.Services;
using Rollbard.Library.Rollers.Interfaces;

namespace OrchidCavalry.Services.Tests
{
    /// <summary>
    /// Bugs found by simulating whole games (the Test play item)
    /// </summary>
    public class TestPlayFixTests
    {
        private static Game SaveAndLoad(Game game)
        {
            // The same settings GameSaver uses
            var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
            return JsonConvert.DeserializeObject<Game>(JsonConvert.SerializeObject(game, settings), settings)!;
        }

        private static Character CreateMember(string name, int victories)
        {
            var character = new Character(name, "Test") { Victories = victories };
            character.UpdateCharacterSkillValue(Skill.Melee, 1);
            return character;
        }

        private static (Game Game, Quest Quest) CreateGameWithQuest(params Character[] party)
        {
            var game = new Game(CreateMember("Leader", 0));
            var ruler = game.AddFaction("Rulers");
            game.AddNewCity("Questville", ruler.Id, "Plain");
            var quest = MonsterQuest.Create("Goblin", "Questville");
            game.AddQuest(quest);

            for (var i = 0; i < party.Length; i++)
            {
                game.AddCharacter(party[i]);
                quest.AssignCharacter(quest.CharacterSlots[i], party[i]);
            }

            return (game, quest);
        }

        [Fact]
        public void Load_CommanderAndQuestCharactersAreTheMembersThemselves()
        {
            var (game, _) = CreateGameWithQuest(CreateMember("Quester", 0));

            var loaded = SaveAndLoad(game);

            Assert.Same(loaded.Characters.Single(x => x.FirstName == "Leader"), loaded.Commander);
            var slot = Assert.Single(loaded.Quests.Single().GetFilledCharacterSlots());
            Assert.Same(loaded.Characters.Single(x => x.FirstName == "Quester"), slot.Character);
            Assert.True(slot.Character!.IsDeployed);
            Assert.False(loaded.Commander!.IsDeployed);
        }

        [Fact]
        public async Task Load_QuestResultsReachTheMember()
        {
            var (game, _) = CreateGameWithQuest(CreateMember("Quester", 0));
            var loaded = SaveAndLoad(game);
            var quest = loaded.Quests.Single();
            quest.Start();
            quest.ResolutionTime = 1;

            await quest.EvaluateQuestAsync(loaded, new FakeDiceRoller(DieResult.Success));

            var member = loaded.Characters.Single(x => x.FirstName == "Quester");
            Assert.False(member.IsDeployed);
            Assert.Equal(1, member.Victories);
        }

        [Fact]
        public async Task Quest_LowestRankRollsFirst()
        {
            // Alphabetically "Captain" comes before "Recruit", but a Recruit is the lower rank
            var captain = CreateMember("Cap", 109);
            var recruit = CreateMember("Rec", 0);
            Assert.Equal("Captain", captain.GetRank());
            var (game, quest) = CreateGameWithQuest(captain, recruit);
            quest.Start();
            quest.ResolutionTime = 1;

            await quest.EvaluateQuestAsync(game, new FakeDiceRoller(DieResult.Success));

            Assert.Equal(1, recruit.Victories);
            Assert.Equal(109, captain.Victories);
        }

        [Fact]
        public void ReplaceLeader_PicksTheHighestRank()
        {
            // Alphabetically "Specialist" comes after "General", but a General is the higher rank
            var game = new Game();
            var specialist = CreateMember("Spec", 11);
            var general = CreateMember("Gen", 500);
            Assert.Equal("Specialist", specialist.GetRank());
            Assert.Equal("General", general.GetRank());
            game.AddCharacter(specialist);
            game.AddCharacter(general);

            Assert.Same(general, game.ReplaceLeader());
        }

        [Fact]
        public async Task NextTurn_ReplacementCommanderHoldsTheCommanderRank()
        {
            var game = new Game(CreateMember("Old", 0));
            game.AddCharacter(CreateMember("New", 0));
            game.KillCharacter(game.Commander!);

            await new GameplayService(new StubCharacterService(), new DiceRoller(), new NoOpQuestService(), new NoOpCityService()).NextTurnAsync(game);

            Assert.True(game.Commander!.IsCommander());
            Assert.Single(game.Characters, x => x.IsCommander());
        }

        [Fact]
        public async Task NextTurn_QuestsInADestroyedCityEndAndTheirCharactersComeHome()
        {
            var quester = CreateMember("Quester", 0);
            var game = new Game(CreateMember("Leader", 0));
            var ruler = game.AddFaction("Rulers");
            // Under 10 people, so the first failed quest always destroys it
            game.AddNewCity("Doomed", ruler.Id, "Plain").Population = 5;
            game.AddNewCity("Safe", ruler.Id, "Plain");
            game.AddCharacter(quester);

            var destroyer = MonsterQuest.Create("Goblin", "Doomed");
            destroyer.Expiration = 1;
            var attended = MarauderQuest.Create("Band", "Band Leader", "Doomed");
            attended.AssignCharacter(attended.CharacterSlots[0], quester);
            attended.Start();
            var elsewhere = MonsterQuest.Create("Goblin", "Safe");
            game.AddQuest(destroyer);
            game.AddQuest(attended);
            game.AddQuest(elsewhere);

            await new GameplayService(new StubCharacterService(), new DiceRoller(), new NoOpQuestService(), new NoOpCityService()).NextTurnAsync(game);

            Assert.DoesNotContain(game.Cities, x => x.Name == "Doomed");
            Assert.Same(elsewhere, Assert.Single(game.Quests));
            Assert.False(quester.IsDeployed);
            Assert.Contains(quester, game.Characters);
            Assert.DoesNotContain(attended.Id, game.SuccessfulQuestIds);
            Assert.Single(game.Alerts, x => x.Header == "Quest Ended" && x.Message == "Doomed has been destroyed. Recruit Quester Test has returned home.");
        }

        [Fact]
        public void EndQuestsInDestroyedCities_AlertsOnlyForQuestsWithCharacters()
        {
            var (game, _) = CreateGameWithQuest(CreateMember("One", 0), CreateMember("Two", 0));
            game.AddQuest(MonsterQuest.Create("Troll", "Questville"));
            game.RemoveCityByName("Questville");

            game.EndQuestsInDestroyedCities();

            Assert.Empty(game.Quests);
            Assert.Equal("Questville has been destroyed. Recruit One Test, Recruit Two Test have returned home.", Assert.Single(game.Alerts).Message);
        }

        [Fact]
        public async Task EndQuestsInDestroyedCities_UniqueQuestNeverComesBack()
        {
            var (game, _) = CreateGameWithQuest();
            game.AddQuest(new BitzDenniganQuest("Questville"));
            game.RemoveCityByName("Questville");
            game.EndQuestsInDestroyedCities();
            var city = game.AddNewCity("Elsewhere", game.Factions[0].Id, "Plain");

            for (var i = 0; i < 50; i++)
            {
                var quest = await new UniqueQuestRetriever().GetUniqueQuestAsync(game, city);
                Assert.NotEqual(BitzDenniganQuest.QuestId, quest!.Id);
            }
        }

        [Fact]
        public void NeedsMandatoryCharacters_UntilEnoughAreAssignedOrTheQuestStarts()
        {
            var quest = new FungalsaurQuest("Questville");
            Assert.True(quest.NeedsMandatoryCharacters());

            quest.AssignCharacter(quest.CharacterSlots[0], CreateMember("One", 0));
            Assert.True(quest.NeedsMandatoryCharacters());

            quest.AssignCharacter(quest.CharacterSlots[1], CreateMember("Two", 0));
            Assert.False(quest.NeedsMandatoryCharacters());

            var started = MonsterQuest.Create("Goblin", "Questville");
            started.Start();
            Assert.False(started.NeedsMandatoryCharacters());
        }

        private class RepeatingNameRoller : IMunicipalityNameRoller
        {
            private int count;

            // Every name comes up twice in a row
            public string Get() => $"City{count++ / 2}";
        }

        [Fact]
        public async Task NewCities_NeverShareAName()
        {
            var game = new Game();
            var service = new CityService(new RepeatingNameRoller(), new FakeFactionRoller(), new FakeBiomeRoller());

            for (var i = 0; i < 50; i++)
            {
                await service.GetUnthreatenedRandomCityAsync(game);
            }

            Assert.True(game.Cities.Count > 1);
            Assert.Equal(game.Cities.Count, game.Cities.Select(x => x.Name).Distinct().Count());
        }
    }
}
