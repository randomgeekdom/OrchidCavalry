using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Quests.Unique;
using OrchidCavalry.Domain.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OrchidCavalry.Services.Tests
{
    public class QuestTimerTests
    {
        private class TimerQuest(int expiration, int resolutionTime, int required = 1) : Quest("Timer Quest", "A test quest", expiration, resolutionTime, required, 3, "TestCity")
        {
            public bool FailStateRan { get; private set; }

            public override Task<string?> EvaluateFailStateAsync(Game game, IDiceRoller diceRoller)
            {
                this.FailStateRan = true;
                return Task.FromResult<string?>("The fail state ran.");
            }

            public override List<QuestResolution> GetQuestResolutions(Game game) =>
                [new QuestResolution(Skill.Melee, "The test quest was won.", "Tester")];
        }

        private static (Game game, Character hero) Arrange()
        {
            var game = new Game();
            var faction = game.AddFaction("CityFaction");
            game.AddNewCity("TestCity", faction.Id, "Plain");
            var hero = new Character("Hero", "One");
            hero.UpdateCharacterSkillValue(Skill.Melee, 4);
            game.AddCharacter(hero);
            return (game, hero);
        }

        [Theory]
        [InlineData(typeof(MarauderQuest), 5, 2)]
        [InlineData(typeof(MonsterQuest), 5, 2)]
        [InlineData(typeof(BitzDenniganQuest), 6, 2)]
        [InlineData(typeof(FungalsaurQuest), 7, 2)]
        [InlineData(typeof(DeathOfTheFairMaidenQuest), 3, 2)]
        public void Quests_HaveTheirTimers(Type questType, int expiration, int resolutionTime)
        {
            Quest quest = questType.Name switch
            {
                nameof(MarauderQuest) => MarauderQuest.Create("Band", "Leader Name", "TestCity"),
                nameof(MonsterQuest) => MonsterQuest.Create("Goblin", "TestCity"),
                nameof(BitzDenniganQuest) => new BitzDenniganQuest("TestCity"),
                nameof(DeathOfTheFairMaidenQuest) => new DeathOfTheFairMaidenQuest("TestCity"),
                _ => new FungalsaurQuest("TestCity"),
            };

            Assert.Equal(expiration, quest.Expiration);
            Assert.Equal(resolutionTime, quest.ResolutionTime);
            Assert.False(quest.HasStarted);
        }

        [Fact]
        public async Task Quest_StartsAfterPrep_ThenResolvesAfterResolutionTime()
        {
            var (game, hero) = Arrange();
            var quest = new TimerQuest(2, 2);
            game.AddQuest(quest);
            quest.AssignCharacter(quest.CharacterSlots[0], hero);
            var dice = new FakeDiceRoller(DieResult.PerfectSuccess);

            Assert.Null(await quest.EvaluateQuestAsync(game, dice));
            Assert.False(quest.HasStarted);
            Assert.Equal(1, quest.Expiration);

            Assert.Null(await quest.EvaluateQuestAsync(game, dice));
            Assert.True(quest.HasStarted);
            Assert.Equal(2, quest.ResolutionTime);

            Assert.Null(await quest.EvaluateQuestAsync(game, dice));
            Assert.Equal(1, quest.ResolutionTime);
            Assert.Contains(quest, game.Quests);

            var result = await quest.EvaluateQuestAsync(game, dice);
            Assert.Contains("The test quest was won.", result);
            Assert.DoesNotContain(quest, game.Quests);
        }

        [Fact]
        public async Task RequiredSlotsUnfilledAtStart_QuestDoesNotHappen_FailStateRuns()
        {
            var (game, hero) = Arrange();
            var other = new Character("Other", "Member");
            game.AddCharacter(other);
            var quest = new TimerQuest(1, 2, required: 2);
            game.AddQuest(quest);
            quest.AssignCharacter(quest.CharacterSlots[0], hero);

            var result = await quest.EvaluateQuestAsync(game, new FakeDiceRoller(DieResult.PerfectSuccess));

            Assert.Equal("The fail state ran.", result);
            Assert.True(quest.FailStateRan);
            Assert.False(quest.HasStarted);
            Assert.DoesNotContain(quest, game.Quests);
            Assert.False(hero.IsDeployed);
            Assert.Equal(0, hero.Victories);
        }

        [Fact]
        public async Task NobodyAssignedAtStart_FailStateRuns()
        {
            var (game, _) = Arrange();
            var quest = new TimerQuest(1, 2);
            game.AddQuest(quest);

            await quest.EvaluateQuestAsync(game, new FakeDiceRoller());

            Assert.True(quest.FailStateRan);
            Assert.DoesNotContain(quest, game.Quests);
        }

        [Fact]
        public void StartedQuest_CharactersCannotBeSwapped()
        {
            var (game, hero) = Arrange();
            var other = new Character("Other", "Member");
            game.AddCharacter(other);
            var quest = new TimerQuest(1, 2);
            game.AddQuest(quest);
            quest.AssignCharacter(quest.CharacterSlots[0], hero);
            quest.Start();

            Assert.False(quest.AssignCharacter(quest.CharacterSlots[0], other));
            Assert.False(quest.AssignCharacter(quest.CharacterSlots[1], other));
            Assert.Same(hero, quest.CharacterSlots[0].Character);
            Assert.Null(quest.CharacterSlots[1].Character);
        }

        [Fact]
        public async Task QuestResolved_SurvivorsAreFreed()
        {
            var (game, hero) = Arrange();
            var quest = new TimerQuest(1, 1);
            game.AddQuest(quest);
            quest.AssignCharacter(quest.CharacterSlots[0], hero);
            quest.HasStarted = true;

            await quest.EvaluateQuestAsync(game, new FakeDiceRoller(DieResult.PerfectSuccess));

            Assert.DoesNotContain(quest, game.Quests);
            Assert.False(hero.IsDeployed);
            Assert.All(quest.CharacterSlots, x => Assert.Null(x.Character));
        }

        [Fact]
        public void OldSave_QuestWithoutResolutionTime_GetsItsQuestsResolutionTime()
        {
            var game = new Game();
            game.AddQuest(MonsterQuest.Create("Goblin", "TestCity"));
            var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
            var json = JObject.Parse(JsonConvert.SerializeObject(game, settings));
            var questJson = (JObject)json["Quests"]![0]!;
            questJson.Remove("ResolutionTime");
            questJson.Remove("HasStarted");

            var loaded = JsonConvert.DeserializeObject<Game>(json.ToString(), settings)!;

            Assert.Equal(2, loaded.Quests.Single().ResolutionTime);
            Assert.False(loaded.Quests.Single().HasStarted);
        }

        [Fact]
        public void DuringPrep_CharactersCanBeSwapped()
        {
            var (game, hero) = Arrange();
            var other = new Character("Other", "Member");
            game.AddCharacter(other);
            var quest = new TimerQuest(3, 2);
            game.AddQuest(quest);
            quest.AssignCharacter(quest.CharacterSlots[0], hero);

            Assert.True(quest.AssignCharacter(quest.CharacterSlots[0], other));

            Assert.Same(other, quest.CharacterSlots[0].Character);
            Assert.False(hero.IsDeployed);
        }
    }
}
