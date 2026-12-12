using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;

namespace OrchidCavalry.Services.Tests
{
    public class AbdulahiSableReviveTests
    {
        /// <summary>
        /// Companions roll in slot order ahead of Abdulahi, who is in the last slot
        /// </summary>
        private static (Game game, MonsterQuest quest, Character abdulahi, Character[] companions) Arrange(int companionCount)
        {
            var game = new Game();
            var faction = game.AddFaction("CityFaction");
            var city = game.AddNewCity("TestCity", faction.Id, "Plain");
            city.Population = 500;

            var quest = MonsterQuest.Create("Goblin", "TestCity");
            quest.HasStarted = true;
            quest.ResolutionTime = 0;
            game.AddQuest(quest);

            var companions = new Character[companionCount];
            for (var i = 0; i < companionCount; i++)
            {
                companions[i] = new Character("Hero", $"{i}");
                companions[i].UpdateCharacterSkillValue(Skill.Melee, 2);
                game.AddCharacter(companions[i]);
                quest.CharacterSlots[i].AssignCharacter(companions[i]);
            }

            var abdulahi = AbdulahiSable.Create();
            game.AddCharacter(abdulahi);
            quest.CharacterSlots[companionCount].AssignCharacter(abdulahi);

            return (game, quest, abdulahi, companions);
        }

        [Fact]
        public async Task MinorSuccess_RevivesCompanion_WhoFightsOn()
        {
            var (game, quest, abdulahi, companions) = Arrange(1);
            // Companion dies, Abdulahi revives, then Abdulahi wins the quest
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess, DieResult.PerfectSuccess);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(companions[0], game.Characters);
            Assert.Contains(abdulahi, game.Characters);
            Assert.Contains("revived", result);
            Assert.True(quest.HasAbdulahiSableRevived);
        }

        [Fact]
        public async Task OnlyOneRevivePerQuest()
        {
            var (game, quest, abdulahi, companions) = Arrange(2);
            // First companion dies and is revived; second dies with no revive roll; Abdulahi wins
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess, DieResult.Catastrophe, DieResult.PerfectSuccess);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(companions[0], game.Characters);
            Assert.DoesNotContain(companions[1], game.Characters);
            Assert.Equal(4, dice.Rolled.Count);
        }

        [Fact]
        public async Task Fail_DoesNotUseUpRevive()
        {
            var (game, quest, abdulahi, companions) = Arrange(2);
            // First companion dies, revive fails; second dies, revive succeeds; Abdulahi wins
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Fail, DieResult.Catastrophe, DieResult.MinorSuccess, DieResult.PerfectSuccess);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.DoesNotContain(companions[0], game.Characters);
            Assert.Contains(companions[1], game.Characters);
            Assert.Contains(abdulahi, game.Characters);
        }

        [Fact]
        public async Task Catastrophe_UsesUpRevive_AndHasQuestRollConsequences()
        {
            var (game, quest, abdulahi, companions) = Arrange(1);
            // Companion dies, Abdulahi's revive is a Catastrophe (he has no artifacts, so he dies too); MinorSuccess stops the rampage
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Catastrophe, DieResult.MinorSuccess);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.DoesNotContain(companions[0], game.Characters);
            Assert.DoesNotContain(abdulahi, game.Characters);
            Assert.True(quest.HasAbdulahiSableRevived);
        }

        [Fact]
        public async Task CannotReviveHimself()
        {
            var (game, quest, abdulahi, _) = Arrange(0);
            // Abdulahi dies; MinorSuccess stops the rampage
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.DoesNotContain(abdulahi, game.Characters);
            Assert.False(quest.HasAbdulahiSableRevived);
            Assert.DoesNotContain("revive", result ?? string.Empty);
        }
    }
}
