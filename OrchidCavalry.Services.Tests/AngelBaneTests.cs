using Newtonsoft.Json;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Services.Tests
{
    public class AngelBaneTests
    {
        [Fact]
        public void NewGame_StartsWithCatharsisOutcasts()
        {
            var faction = NewGame().Factions.Single(x => x.Id == FixedFactions.CatharsisOutcastsId);

            Assert.Equal("The Catharsis Outcasts", faction.Name);
            Assert.Equal(4, faction.OrchidCavalryReputation);
        }

        [Theory]
        [InlineData(25, false)]
        [InlineData(26, true)]
        [InlineData(27, true)]
        public void JoinsOnlyAtRequiredReputation(int reputation, bool joins)
        {
            var game = NewGame(reputation);

            AngelBane.JoinIfReady(game);

            Assert.Equal(joins, game.Characters.Any(x => x.Id == AngelBane.CharacterId));
            Assert.Equal(joins, game.Alerts.Any(x => x.Header == "New Character Joined"));
        }

        [Fact]
        public void DoesNotRejoinAfterDeath_EvenAfterReload()
        {
            var game = NewGame(26);
            AngelBane.JoinIfReady(game);
            game.KillCharacter(game.Characters.Single(x => x.Id == AngelBane.CharacterId));

            var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
            var loaded = JsonConvert.DeserializeObject<Game>(JsonConvert.SerializeObject(game, settings), settings)!;
            AngelBane.JoinIfReady(loaded);

            Assert.Single(loaded.Factions, x => x.Id == FixedFactions.CatharsisOutcastsId);
            Assert.DoesNotContain(loaded.Characters, x => x.Id == AngelBane.CharacterId);
        }

        [Fact]
        public void HasExpectedTitleAndSkills()
        {
            var character = AngelBane.Create();

            Assert.Equal("Angel Bane", character.GetName());
            Assert.Equal(["The Zoologist"], character.Titles);
            Assert.Equal(
                new Dictionary<Skill, int> { [Skill.Knowledge] = 2, [Skill.Destiny] = 1, [Skill.Wealth] = 1, [Skill.Willpower] = 1 },
                character.Skills.ToDictionary(x => x.Skill, x => (int)x.Value.Value));
        }

        [Fact]
        public void JoinsCarryingBookOfDuress()
        {
            var game = NewGame(26);

            AngelBane.JoinIfReady(game);

            var artifact = Assert.Single(game.Characters.Single(x => x.Id == AngelBane.CharacterId).Artifacts);
            Assert.Equal(FixedArtifacts.BookOfDuressId, artifact.Id);
            Assert.Equal("The Book of Duress", artifact.Name);
        }

        [Fact]
        public void BookOfDuress_SurvivesSaveAndLoad()
        {
            var game = NewGame(26);
            AngelBane.JoinIfReady(game);

            var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
            var loaded = JsonConvert.DeserializeObject<Game>(JsonConvert.SerializeObject(game, settings), settings)!;

            var artifact = Assert.Single(loaded.Characters.Single(x => x.Id == AngelBane.CharacterId).Artifacts);
            Assert.Equal(FixedArtifacts.BookOfDuressId, artifact.Id);
            Assert.Equal("The Book of Duress", artifact.Name);
        }

        [Fact]
        public async Task NextTurn_AngelBaneJoinsOnce()
        {
            var game = NewGame(26);
            for (var i = 0; i < 8; i++)
            {
                game.AddCharacter(new Character($"Member{i}", "Test"));
            }

            var service = new GameplayService(new StubCharacterService(), new DiceRoller(), new NoOpQuestService(), new NoOpCityService());
            await service.NextTurnAsync(game);
            await service.NextTurnAsync(game);

            Assert.Single(game.Characters, x => x.Id == AngelBane.CharacterId);
        }

        private static Game NewGame(int? reputation = null)
        {
            var game = new Game(new Character("Test", "Orchid"));
            if (reputation != null)
            {
                game.Factions.Single(x => x.Id == FixedFactions.CatharsisOutcastsId).OrchidCavalryReputation = reputation.Value;
            }

            return game;
        }
    }
}
