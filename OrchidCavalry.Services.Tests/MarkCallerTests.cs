using Newtonsoft.Json;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Services.Tests
{
    public class MarkCallerTests
    {
        private class CountdownQuest(int expiration) : Quest("Countdown Quest", "A test quest", expiration, 1, 3, "TestCity")
        {
            public override Task<string?> EvaluateFailStateAsync(Game game, IDiceRoller diceRoller) => Task.FromResult<string?>(null);

            public override List<QuestResolution> GetQuestResolutions(Game game) =>
                [new QuestResolution(Skill.Melee, "The test quest was won.", "Tester")];
        }

        [Fact]
        public void NewGame_StartsWithMemoranda()
        {
            var faction = NewGame().Factions.Single(x => x.Id == FixedFactions.MemorandaId);

            Assert.Equal("The Memoranda", faction.Name);
            Assert.Equal(12, faction.OrchidCavalryReputation);
        }

        [Theory]
        [InlineData(19, false)]
        [InlineData(20, true)]
        [InlineData(21, true)]
        public void JoinsOnlyAtRequiredReputation(int reputation, bool joins)
        {
            var game = NewGame(reputation);

            MarkCaller.JoinIfReady(game);

            Assert.Equal(joins, game.Characters.Any(x => x.Id == MarkCaller.CharacterId));
            Assert.Equal(joins, game.Alerts.Any(x => x.Header == "New Character Joined" && x.Message == "Mark Caller The Airshipmen of The Memoranda has joined."));
        }

        [Fact]
        public void DoesNotRejoinAfterDeath_EvenAfterReload()
        {
            var game = NewGame(20);
            MarkCaller.JoinIfReady(game);
            game.KillCharacter(game.Characters.Single(x => x.Id == MarkCaller.CharacterId));

            var loaded = SaveAndLoad(game);
            MarkCaller.JoinIfReady(loaded);

            Assert.DoesNotContain(loaded.Characters, x => x.Id == MarkCaller.CharacterId);
        }

        [Fact]
        public void HasExpectedTitleSkillsAndAirship()
        {
            var character = MarkCaller.Create();

            Assert.Equal("Mark Caller", character.GetName());
            Assert.Equal(["The Airshipmen"], character.Titles);
            Assert.Equal(
                new Dictionary<Skill, int> { [Skill.Tinker] = 3, [Skill.Willpower] = 2, [Skill.Wealth] = 2, [Skill.Assist] = 1, [Skill.Target] = 1, [Skill.Resilience] = 1 },
                character.Skills.ToDictionary(x => x.Skill, x => (int)x.Value.Value));

            var vehicle = Assert.Single(character.Vehicles);
            Assert.Equal(FixedVehicles.DryadExpressId, vehicle.Id);
            Assert.Equal("The Dryad Express", vehicle.Name);
            Assert.Equal("An airship. When the pilot is first assigned to a quest, the quest's countdown drops by 1.", vehicle.Description);
            Assert.Empty(character.Artifacts);
        }

        [Fact]
        public void DryadExpress_SurvivesSaveAndLoad()
        {
            var game = NewGame(20);
            MarkCaller.JoinIfReady(game);

            var loaded = SaveAndLoad(game);

            var vehicle = Assert.Single(loaded.Characters.Single(x => x.Id == MarkCaller.CharacterId).Vehicles);
            Assert.Equal(FixedVehicles.DryadExpressId, vehicle.Id);
            Assert.Equal("The Dryad Express", vehicle.Name);
        }

        [Fact]
        public async Task NextTurn_MarkCallerJoinsOnce()
        {
            var game = NewGame(20);
            for (var i = 0; i < 8; i++)
            {
                game.AddCharacter(new Character($"Member{i}", "Test"));
            }

            var service = new GameplayService(new StubCharacterService(), new DiceRoller(), new NoOpQuestService(), new NoOpCityService());
            await service.NextTurnAsync(game);
            await service.NextTurnAsync(game);

            Assert.Single(game.Characters, x => x.Id == MarkCaller.CharacterId);
        }

        [Fact]
        public void AssigningPilot_CutsCountdownByOne()
        {
            var quest = new CountdownQuest(3);

            quest.AssignCharacter(quest.CharacterSlots[0], MarkCaller.Create());

            Assert.Equal(2, quest.Expiration);
        }

        [Fact]
        public void AssigningNonPilot_DoesNotCutCountdown()
        {
            var quest = new CountdownQuest(3);

            quest.AssignCharacter(quest.CharacterSlots[0], new Character("Plain", "Member"));

            Assert.Equal(3, quest.Expiration);
        }

        [Fact]
        public void ReassigningPilot_OnlyCutsOncePerQuest()
        {
            var quest = new CountdownQuest(3);
            var mark = MarkCaller.Create();

            quest.AssignCharacter(quest.CharacterSlots[0], mark);
            quest.CharacterSlots[0].UnassignCharacter();
            quest.AssignCharacter(quest.CharacterSlots[1], mark);

            Assert.Equal(2, quest.Expiration);
        }

        [Fact]
        public void NewPilot_DoesNotCutAgainOnSameQuest()
        {
            var quest = new CountdownQuest(3);
            var mark = MarkCaller.Create();
            var heir = new Character("New", "Pilot");

            quest.AssignCharacter(quest.CharacterSlots[0], mark);
            quest.CharacterSlots[0].UnassignCharacter();
            heir.AddVehicle(mark.Vehicles.Single());
            mark.Vehicles.Clear();
            quest.AssignCharacter(quest.CharacterSlots[1], heir);

            Assert.Equal(2, quest.Expiration);
        }

        [Fact]
        public void AssigningPilot_AtZero_DoesNothing()
        {
            var quest = new CountdownQuest(0);

            quest.AssignCharacter(quest.CharacterSlots[0], MarkCaller.Create());

            Assert.Equal(0, quest.Expiration);
        }

        [Fact]
        public void PilotDeath_AirshipGoesToHighestTinker()
        {
            var game = new Game();
            var mark = MarkCaller.Create();
            var low = new Character("Low", "Tinker");
            low.UpdateCharacterSkillValue(Skill.Tinker, 1);
            var high = new Character("High", "Tinker");
            high.UpdateCharacterSkillValue(Skill.Tinker, 2);
            game.AddCharacter(mark);
            game.AddCharacter(low);
            game.AddCharacter(high);

            game.KillCharacter(mark);

            Assert.Equal(FixedVehicles.DryadExpressId, Assert.Single(high.Vehicles).Id);
            Assert.Empty(low.Vehicles);
            Assert.Empty(game.LostVehicles);
        }

        [Fact]
        public void PilotDeath_TinkerTie_GoesToHighestRank()
        {
            var game = new Game();
            var mark = MarkCaller.Create();
            var recruit = new Character("Green", "Recruit");
            recruit.UpdateCharacterSkillValue(Skill.Tinker, 2);
            var veteran = new Character("Old", "Veteran") { Victories = 20 };
            veteran.UpdateCharacterSkillValue(Skill.Tinker, 2);
            game.AddCharacter(mark);
            game.AddCharacter(recruit);
            game.AddCharacter(veteran);

            game.KillCharacter(mark);

            Assert.Single(veteran.Vehicles);
            Assert.Empty(recruit.Vehicles);
        }

        [Fact]
        public void PilotDeath_TinkerTie_CommanderOutranksEveryone()
        {
            var game = new Game();
            var mark = MarkCaller.Create();
            var general = new Character("Top", "General") { Victories = 1000 };
            general.UpdateCharacterSkillValue(Skill.Tinker, 2);
            var commander = new Character("The", "Commander");
            commander.MakeCommander();
            commander.UpdateCharacterSkillValue(Skill.Tinker, 2);
            game.AddCharacter(mark);
            game.AddCharacter(general);
            game.AddCharacter(commander);

            game.KillCharacter(mark);

            Assert.Single(commander.Vehicles);
            Assert.Empty(general.Vehicles);
        }

        [Fact]
        public void PilotDeath_NoMembersLeft_AirshipIsLostToTheWorld()
        {
            var game = new Game();
            var mark = MarkCaller.Create();
            game.AddCharacter(mark);

            game.KillCharacter(mark);

            Assert.Equal(FixedVehicles.DryadExpressId, Assert.Single(game.LostVehicles).Id);
            Assert.Empty(mark.Vehicles);
            Assert.Empty(game.Alerts);
        }

        [Fact]
        public async Task FatalRoll_AirshipDoesNotSavePilot()
        {
            var game = new Game();
            var faction = game.AddFaction("CityFaction");
            game.AddNewCity("TestCity", faction.Id, "Plain");
            var mark = MarkCaller.Create();
            var other = new Character("Other", "Member");
            game.AddCharacter(mark);
            game.AddCharacter(other);
            var quest = new CountdownQuest(0);
            game.AddQuest(quest);
            quest.CharacterSlots[0].AssignCharacter(mark);

            await quest.EvaluateQuestAsync(game, new FakeDiceRoller(DieResult.Catastrophe));

            Assert.DoesNotContain(mark, game.Characters);
            Assert.Single(other.Vehicles);
        }

        [Fact]
        public void BookOfDuress_HasDescription()
        {
            Assert.Equal("A book bound in red leather.  Something strange with it.", FixedArtifacts.CreateBookOfDuress().Description);
        }

        private static Game SaveAndLoad(Game game)
        {
            var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
            return JsonConvert.DeserializeObject<Game>(JsonConvert.SerializeObject(game, settings), settings)!;
        }

        private static Game NewGame(int? reputation = null)
        {
            var game = new Game(new Character("Test", "Orchid"));
            if (reputation != null)
            {
                game.Factions.Single(x => x.Id == FixedFactions.MemorandaId).OrchidCavalryReputation = reputation.Value;
            }

            return game;
        }
    }
}
