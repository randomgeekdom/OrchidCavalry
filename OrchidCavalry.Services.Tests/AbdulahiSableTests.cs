using Newtonsoft.Json;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Services.Tests
{
    public class AbdulahiSableTests
    {
        [Fact]
        public void NewGame_StartsWithNecromanticLeague()
        {
            var faction = NewGame().Factions.Single(x => x.Id == FixedFactions.NecromanticLeagueId);

            Assert.Equal("The Necromantic League", faction.Name);
            Assert.Equal(12, faction.OrchidCavalryReputation);
        }

        [Theory]
        [InlineData(27, false)]
        [InlineData(28, true)]
        [InlineData(29, true)]
        public void JoinsOnlyAtRequiredReputation(int reputation, bool joins)
        {
            var game = NewGame(reputation);

            AbdulahiSable.JoinIfReady(game);

            Assert.Equal(joins, game.Characters.Any(x => x.Id == AbdulahiSable.CharacterId));
            Assert.Equal(joins, game.Alerts.Any(x => x.Header == "New Character Joined"));
        }

        [Fact]
        public void DoesNotRejoinAfterDeath_EvenAfterReload()
        {
            var game = NewGame(28);
            AbdulahiSable.JoinIfReady(game);
            game.KillCharacter(game.Characters.Single(x => x.Id == AbdulahiSable.CharacterId));

            var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
            var loaded = JsonConvert.DeserializeObject<Game>(JsonConvert.SerializeObject(game, settings), settings)!;
            AbdulahiSable.JoinIfReady(loaded);

            Assert.Single(loaded.Factions, x => x.Id == FixedFactions.NecromanticLeagueId);
            Assert.DoesNotContain(loaded.Characters, x => x.Id == AbdulahiSable.CharacterId);
        }

        [Fact]
        public void HasExpectedTitleAndSkills()
        {
            var character = AbdulahiSable.Create();

            Assert.Equal("Abdulahi Sable", character.GetName());
            Assert.Equal(["The Reanimator"], character.Titles);
            Assert.Equal(
                new Dictionary<Skill, int> { [Skill.Aura] = 1, [Skill.Influence] = 1, [Skill.Resilience] = 1 },
                character.Skills.ToDictionary(x => x.Skill, x => (int)x.Value.Value));
        }

        [Fact]
        public async Task NextTurn_AbdulahiSableJoinsOnce()
        {
            var game = NewGame(28);
            for (var i = 0; i < 8; i++)
            {
                game.AddCharacter(new Character($"Member{i}", "Test"));
            }

            var service = new GameplayService(new StubCharacterService(), new DiceRoller(), new NoOpQuestService(), new NoOpCityService());
            await service.NextTurnAsync(game);
            await service.NextTurnAsync(game);

            Assert.Single(game.Characters, x => x.Id == AbdulahiSable.CharacterId);
        }

        private static Game NewGame(int? reputation = null)
        {
            var game = new Game(new Character("Test", "Orchid"));
            if (reputation != null)
            {
                game.Factions.Single(x => x.Id == FixedFactions.NecromanticLeagueId).OrchidCavalryReputation = reputation.Value;
            }

            return game;
        }
    }
}
