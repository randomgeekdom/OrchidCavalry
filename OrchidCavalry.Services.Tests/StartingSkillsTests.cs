using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Services;
using Rollbard.Library.Enumerations;
using Rollbard.Library.Rollers.Interfaces;

namespace OrchidCavalry.Services.Tests
{
    public class StartingSkillsTests
    {
        private class FakeNameRoller : INameRoller
        {
            public string Get() => "Test Conscript";

            public string GetFirstName(Gender gender) => "Test";

            public string GetLastName() => "Conscript";
        }

        [Fact]
        public void CreateStartingCommander_Has12SkillPoints()
        {
            var service = new CharacterService(new FakeNameRoller(), new DiceRoller());

            for (var i = 0; i < 100; i++)
            {
                var commander = service.CreateStartingCommander("Boyd");

                Assert.Equal("Boyd Orchid", commander.GetName());
                Assert.Equal(12, commander.Skills.Sum(x => (int)x.Value));
            }
        }

        [Fact]
        public void AddRandomSkillPoints_EachPointGoesToTheRolledSkill()
        {
            var diceRoller = new FakeDiceRoller();
            foreach (var index in new[] { (int)Skill.Melee, (int)Skill.Melee, (int)Skill.Sense })
            {
                diceRoller.Numbers.Enqueue(index);
            }

            var character = new Character("Test", "Character");
            character.AddRandomSkillPoints(3, diceRoller);

            Assert.Equal(2, character.Skills.Count);
            Assert.Equal(2, (int)character.Skills.Single(x => x.Skill == Skill.Melee).Value);
            Assert.Equal(1, (int)character.Skills.Single(x => x.Skill == Skill.Sense).Value);
        }

        [Fact]
        public void AddRandomSkillPoints_CanReachEveryOneOfTheFifteenSkills()
        {
            var diceRoller = new FakeDiceRoller();
            var allSkills = Enum.GetValues<Skill>();
            for (int i = 0; i < allSkills.Length; i++)
            {
                diceRoller.Numbers.Enqueue(i);
            }

            var character = new Character("Test", "Character");
            character.AddRandomSkillPoints(allSkills.Length, diceRoller);

            Assert.Equal(15, allSkills.Length);
            Assert.All(allSkills, skill => Assert.Equal(1, (int)character.Skills.Single(x => x.Skill == skill).Value));
        }

        [Fact]
        public void AddRandomSkillPoints_SkillAtSixIsSkippedSoThePointGoesElsewhere()
        {
            var character = new Character("Test", "Character");
            character.UpdateCharacterSkillValue(Skill.Assist, 6);

            // Index 0 would be Assist, but Assist is full, so index 0 is now Aura
            var diceRoller = new FakeDiceRoller();
            diceRoller.Numbers.Enqueue(0);
            character.AddRandomSkillPoints(1, diceRoller);

            Assert.Equal(6, (int)character.Skills.Single(x => x.Skill == Skill.Assist).Value);
            Assert.Equal(1, (int)character.Skills.Single(x => x.Skill == Skill.Aura).Value);
        }

        [Fact]
        public void AddRandomSkillPoints_NoPointIsLostWhenSkillsFillUp()
        {
            // Every roll picks the first open skill, so points pile up until each skill fills
            var character = new Character("Test", "Character");
            character.AddRandomSkillPoints(20, new FakeDiceRoller());

            Assert.Equal(20, character.Skills.Sum(x => (int)x.Value));
            Assert.All(character.Skills, x => Assert.True(x.Value <= 6));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(6)]
        public void GenerateCharacter_SpreadsAD6OfSkillPoints(int roll)
        {
            var diceRoller = new FakeDiceRoller();
            diceRoller.Numbers.Enqueue(roll);

            var character = new CharacterService(new FakeNameRoller(), diceRoller).GenerateCharacter();

            Assert.Equal(roll, character.Skills.Sum(x => (int)x.Value));
        }

        [Fact]
        public void GenerateCharacter_RollsBetweenOneAndSix()
        {
            var diceRoller = new RecordingDiceRoller();

            new CharacterService(new FakeNameRoller(), diceRoller).GenerateCharacter();

            Assert.Equal((1, 6), diceRoller.Ranges.First());
        }

        [Theory]
        [InlineData(1, 11)]
        [InlineData(10, 20)]
        public void MarauderLeaderJoins_WithD10PlusTenSkillPoints(int roll, int expectedPoints)
        {
            var game = new Game();
            var quest = new MarauderQuest("Marauders", "Marauders attack", "The Band", "Grim Leader", "TestCity");
            var diceRoller = new FakeDiceRoller();
            diceRoller.Numbers.Enqueue(roll);

            // Spread the points evenly so no skill passes its cap of 6
            for (int i = 0; i < expectedPoints; i++)
            {
                diceRoller.Numbers.Enqueue(i % 15);
            }

            quest.GetQuestResolutions(game).Single(x => x.Skill == Skill.Influence).ExtraAction!.Invoke(diceRoller);

            var leader = game.Characters.Single(x => x.GetName() == "Grim Leader");
            Assert.Equal(expectedPoints, leader.Skills.Sum(x => (int)x.Value));
        }

        [Fact]
        public void MarauderLeaderJoins_RollsBetweenOneAndTen()
        {
            var game = new Game();
            var quest = new MarauderQuest("Marauders", "Marauders attack", "The Band", "Grim Leader", "TestCity");
            var diceRoller = new RecordingDiceRoller();

            quest.GetQuestResolutions(game).Single(x => x.Skill == Skill.Influence).ExtraAction!.Invoke(diceRoller);

            Assert.Equal((1, 10), diceRoller.Ranges.First());
        }

        private class RecordingDiceRoller : IDiceRoller
        {
            public List<(int Min, int Max)> Ranges { get; } = [];

            public bool FlipCoin() => true;

            public DieResult Roll(int modifier = 0, bool isDebilitated = false, bool isEnhanced = false) => DieResult.Fail;

            public int RollNumber(int min, int max)
            {
                Ranges.Add((min, max));
                return min;
            }
        }
    }
}
