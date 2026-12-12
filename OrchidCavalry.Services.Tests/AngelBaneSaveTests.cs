using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;

namespace OrchidCavalry.Services.Tests
{
    public class AngelBaneSaveTests
    {
        /// <summary>
        /// Companions roll in slot order ahead of Angel, who is in the last slot
        /// </summary>
        private static (Game game, Quest quest, Character angel, Character[] companions) Arrange(int companionCount, Quest? quest = null)
        {
            var game = new Game();
            var faction = game.AddFaction("CityFaction");
            var city = game.AddNewCity("TestCity", faction.Id, "Plain");
            city.Population = 500;

            quest ??= MonsterQuest.Create("Goblin", "TestCity");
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

            var angel = AngelBane.Create();
            // These tests are about saves and deaths, so Angel's Book of Duress is set aside
            angel.Artifacts.Clear();
            game.AddCharacter(angel);
            quest.CharacterSlots[companionCount].AssignCharacter(angel);

            return (game, quest, angel, companions);
        }

        [Fact]
        public async Task MinorSuccess_SavesCompanion_WhoWithdraws()
        {
            var (game, quest, angel, companions) = Arrange(1);
            // Companion's fatal roll, Angel's save, then Angel (the only one left) wins the quest
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess, DieResult.PerfectSuccess);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(companions[0], game.Characters);
            Assert.Contains(angel, game.Characters);
            Assert.Contains("saved", result);
            Assert.DoesNotContain("killed in action", result);
            Assert.True(quest.HasAngelBaneSaved);
            Assert.Equal(3, dice.Rolled.Count);
        }

        [Fact]
        public async Task OnlyOneSavePerQuest()
        {
            var (game, quest, angel, companions) = Arrange(2);
            // First companion saved; second dies with no save roll; Angel wins
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess, DieResult.Catastrophe, DieResult.PerfectSuccess);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(companions[0], game.Characters);
            Assert.DoesNotContain(companions[1], game.Characters);
            Assert.Equal(4, dice.Rolled.Count);
        }

        [Fact]
        public async Task Fail_DoesNotUseUpSave()
        {
            var (game, quest, angel, companions) = Arrange(2);
            // First companion dies (save Fails); second is saved; Angel wins
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Fail, DieResult.Catastrophe, DieResult.MinorSuccess, DieResult.PerfectSuccess);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.DoesNotContain(companions[0], game.Characters);
            Assert.Contains(companions[1], game.Characters);
            Assert.Contains(angel, game.Characters);
        }

        [Fact]
        public async Task Catastrophe_UsesUpSave_AndHasQuestRollConsequences()
        {
            var (game, quest, angel, companions) = Arrange(1);
            // Companion's fatal roll; Angel's save is a Catastrophe, so both die; MinorSuccess stops the rampage
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Catastrophe, DieResult.MinorSuccess);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.DoesNotContain(companions[0], game.Characters);
            Assert.DoesNotContain(angel, game.Characters);
            Assert.True(quest.HasAngelBaneSaved);
        }

        [Fact]
        public async Task CanSaveThemself_AndWithdraws()
        {
            var (game, quest, angel, _) = Arrange(0);
            // Angel's fatal roll, Angel saves themself and withdraws; MinorSuccess stops the rampage
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess, DieResult.MinorSuccess);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(angel, game.Characters);
            Assert.Contains("saved themself", result);
            Assert.Empty(quest.GetFilledCharacterSlots());
        }

        [Fact]
        public async Task FatalSelfSave_KillsThemOnlyOnce()
        {
            var (game, quest, angel, _) = Arrange(0);
            // Angel's fatal roll, then a Catastrophe save; MinorSuccess stops the rampage
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Catastrophe, DieResult.MinorSuccess);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.DoesNotContain(angel, game.Characters);
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(result!, "killed in action"));
            Assert.Equal(3, dice.Rolled.Count);
        }

        [Fact]
        public async Task NoSave_OnMarauderQuest()
        {
            var (game, quest, angel, companions) = Arrange(1, MarauderQuest.Create("Red Riders", "Bold Leader", "TestCity"));
            // Companion dies with no save roll; Angel wins
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.PerfectSuccess);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.DoesNotContain(companions[0], game.Characters);
            Assert.False(quest.HasAngelBaneSaved);
            Assert.Equal(2, dice.Rolled.Count);
        }

        [Fact]
        public async Task SaveComesBeforeArtifact()
        {
            var (game, quest, angel, companions) = Arrange(1);
            var artifact = new Artifact("Lucky Charm");
            companions[0].AddArtifact(artifact);
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess, DieResult.PerfectSuccess);

            await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(artifact, companions[0].Artifacts);
        }

        [Fact]
        public async Task FatalSelfSave_WithBookOfDuress_LosesBookInsteadOfDying()
        {
            var (game, quest, angel, _) = Arrange(0);
            angel.AddArtifact(FixedArtifacts.CreateBookOfDuress());
            // Angel's fatal roll, then a Catastrophe save; the Book is lost instead and Angel withdraws; MinorSuccess stops the rampage
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Catastrophe, DieResult.MinorSuccess);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(angel, game.Characters);
            Assert.Empty(angel.Artifacts);
            Assert.Contains(game.LostArtifacts, x => x.Id == FixedArtifacts.BookOfDuressId);
            Assert.Contains("Angel Bane lost The Book of Duress but survived", result);
        }

        [Fact]
        public async Task SableRevivesAfterFailedSave()
        {
            var (game, quest, angel, companions) = Arrange(1);
            var abdulahi = AbdulahiSable.Create();
            game.AddCharacter(abdulahi);
            quest.CharacterSlots[2].AssignCharacter(abdulahi);
            // Companion's fatal roll, Angel's save Fails, Abdulahi revives, companion fights on and wins
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Fail, DieResult.MinorSuccess, DieResult.PerfectSuccess);

            var result = await quest.EvaluateQuestAsync(game, dice);

            Assert.Contains(companions[0], game.Characters);
            Assert.Contains("revived", result);
            Assert.False(quest.HasAngelBaneSaved);
            Assert.True(quest.HasAbdulahiSableRevived);
        }
    }
}
