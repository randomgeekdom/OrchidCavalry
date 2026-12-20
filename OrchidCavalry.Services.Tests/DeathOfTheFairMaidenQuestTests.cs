using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests.Unique;

namespace OrchidCavalry.Services.Tests
{
    public class DeathOfTheFairMaidenQuestTests
    {
        private const string FailText = "The Fair Maiden's killer was never found.";

        private static (Game game, Faction faction, Character[] party, DeathOfTheFairMaidenQuest quest) Arrange()
        {
            var game = new Game();
            var faction = game.AddFaction("CityFaction");
            game.AddNewCity("TestCity", faction.Id, "Forest");

            var quest = new DeathOfTheFairMaidenQuest("TestCity") { HasStarted = true, ResolutionTime = 0 };
            game.AddQuest(quest);

            var party = new Character[3];
            for (int i = 0; i < party.Length; i++)
            {
                party[i] = new Character("Hero", $"Number{i}");
                party[i].UpdateCharacterSkillValue(Skill.Deduction, 2);
                party[i].UpdateCharacterSkillValue(Skill.Destiny, 2);
                party[i].UpdateCharacterSkillValue(Skill.Assist, 2);
                game.AddCharacter(party[i]);
                quest.CharacterSlots[i].AssignCharacter(party[i]);
            }

            return (game, faction, party, quest);
        }

        [Fact]
        public void Quest_HasItsDesign()
        {
            var quest = new DeathOfTheFairMaidenQuest("TestCity");

            Assert.Equal("Death of the Fair Maiden", quest.Title);
            Assert.Equal("A vassal of the Faerie Kingdom has been slain near TestCity.  Discover what has happened.", quest.Description);
            Assert.Equal(3, quest.GetRequiredNumberOfCharacters());
            Assert.Equal(6, quest.GetMaxNumberOfCharacters());
            var coat = Assert.Single(quest.Artifacts);
            Assert.Equal(FixedArtifacts.FaerieCoatId, coat.Id);
            Assert.Equal("Faerie Coat", coat.Name);
            Assert.Equal("Glittering coat belonging to one of the fair folk.", coat.Description);
        }

        [Fact]
        public async Task AllStagesSucceed_WinnerIsSaviorAndGetsTheFaerieCoat()
        {
            var (game, faction, party, quest) = Arrange();
            // Stage 1 (Deduction), stage 2 (Destiny), then the final Assist roll
            var dice = new FakeDiceRoller(DieResult.Success, DieResult.Success, DieResult.Success);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Equal(3, dice.Rolled.Count);
            var winner = party[0];
            Assert.Contains("The Fair Maiden, though killed, destiny has decided that she was to be spared and has been miraculously been brought back to life.", result);
            Assert.Contains($"As a reward {winner.GetNameAndRank()} has been given a Faerie Coat", result);
            Assert.Contains("Savior of the Fair Maiden", winner.Titles);
            var coat = Assert.Single(winner.Artifacts);
            Assert.Equal(FixedArtifacts.FaerieCoatId, coat.Id);
            Assert.Equal(1, faction.OrchidCavalryReputation);
            Assert.Contains(quest.Id, game.SuccessfulQuestIds);
            Assert.DoesNotContain(FailText, result);
        }

        [Fact]
        public async Task PartyWipedInStageOne_ShowsFailText()
        {
            var (game, faction, party, quest) = Arrange();
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Catastrophe, DieResult.Catastrophe);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(FailText, result);
            Assert.Equal(0, faction.OrchidCavalryReputation);
            Assert.All(party, x => Assert.Empty(x.Artifacts));
        }

        [Fact]
        public async Task PartyWipedInStageTwo_AfterKillerFound_ShowsTheSameFailText()
        {
            var (game, faction, party, quest) = Arrange();
            var dice = new FakeDiceRoller(DieResult.Success, DieResult.Catastrophe, DieResult.Catastrophe, DieResult.Catastrophe);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(FailText, result);
            Assert.Equal(0, faction.OrchidCavalryReputation);
        }

        [Fact]
        public async Task NotEnoughCharacters_ShowsFailText()
        {
            var game = new Game();
            var faction = game.AddFaction("CityFaction");
            game.AddNewCity("TestCity", faction.Id, "Forest");
            var quest = new DeathOfTheFairMaidenQuest("TestCity") { Expiration = 1 };
            game.AddQuest(quest);
            var hero = new Character("Hero", "Alone");
            game.AddCharacter(hero);
            quest.AssignCharacter(quest.CharacterSlots[0], hero);

            var result = await quest.EvaluateQuestAsync(game, new FakeDiceRoller());

            Assert.Equal(FailText, result);
            Assert.DoesNotContain(quest, game.Quests);
        }

        [Fact]
        public void RefreshFixedContent_UpdatesFaerieCoatDescription()
        {
            var game = new Game();
            var hero = new Character("Hero", "One");
            game.AddCharacter(hero);
            var coat = FixedArtifacts.CreateFaerieCoat();
            coat.Description = "Old text";
            hero.AddArtifact(coat);

            game.RefreshFixedContent();

            Assert.Equal("Glittering coat belonging to one of the fair folk.", coat.Description);
        }
    }
}
