using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;

namespace OrchidCavalry.Services.Tests
{
    public class ThoughtHatTests
    {
        [Theory]
        [InlineData(3, 4)]
        [InlineData(5, 6)]
        [InlineData(6, 6)]
        public void Hat_AddsOneKnowledgeWhileHeld_NeverPastSix(int knowledge, int expected)
        {
            var character = new Character("Hero", "One");
            character.UpdateCharacterSkillValue(Skill.Knowledge, knowledge);
            character.AddArtifact(FixedArtifacts.CreateThoughtHat());

            Assert.Equal(expected, character.GetEffectiveSkillValue(Skill.Knowledge));
            Assert.Equal(knowledge, (int)character.Skills.Single(x => x.Skill == Skill.Knowledge).Value);
        }

        [Fact]
        public void Hat_WithNoKnowledge_GivesOne()
        {
            var character = new Character("Hero", "One");
            character.AddArtifact(FixedArtifacts.CreateThoughtHat());

            Assert.Equal(1, character.GetEffectiveSkillValue(Skill.Knowledge));
            Assert.Equal(0, character.GetEffectiveSkillValue(Skill.Destiny));
        }

        [Fact]
        public void LosingTheHat_RemovesTheBonus_AndSendsItToLostArtifacts()
        {
            var game = new Game();
            var character = new Character("Hero", "One");
            character.UpdateCharacterSkillValue(Skill.Knowledge, 3);
            character.AddArtifact(FixedArtifacts.CreateThoughtHat());

            var lost = game.LoseRandomArtifact(character);

            Assert.Equal(FixedArtifacts.ThoughtHatId, lost!.Id);
            Assert.Contains(lost, game.LostArtifacts);
            Assert.Equal(3, character.GetEffectiveSkillValue(Skill.Knowledge));
        }

        [Fact]
        public async Task QuestRoll_UsesTheHatBonus_EvenWithNoKnowledgePoints()
        {
            var game = new Game();
            var ruler = game.AddFaction("Ruler");
            game.AddNewCity("TestCity", ruler.Id, "Plain");
            var quest = new KnowledgeQuest("TestCity");
            game.AddQuest(quest);
            var character = new Character("Hero", "One");
            character.AddArtifact(FixedArtifacts.CreateThoughtHat());
            game.AddCharacter(character);
            quest.CharacterSlots[0].AssignCharacter(character);
            quest.HasStarted = true;
            quest.ResolutionTime = 0;
            var dice = new FakeDiceRoller(DieResult.Success);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.Equal(1, dice.Modifiers[0]);
        }

        private class KnowledgeQuest(string cityName) : Quest("Test", "Test quest.", 4, 4, 1, 1, cityName)
        {
            public override List<QuestResolution> GetQuestResolutions(Game game) =>
                [new QuestResolution(Skill.Knowledge, "Done.", "Tester", 0)];

            public override Task<string?> EvaluateFailStateAsync(Game game, Domain.Services.IDiceRoller diceRoller) => Task.FromResult<string?>(null);
        }
    }
}
