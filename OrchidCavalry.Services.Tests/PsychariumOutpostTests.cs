using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;

namespace OrchidCavalry.Services.Tests
{
    public class PsychariumOutpostTests
    {
        private static (Game game, City outpost, Faction blastLegion) Arrange()
        {
            var game = new Game(new Character("Commander", "Test"));
            var outpost = game.Cities.Single(x => x.Id == PsychariumOutpost.CityId);
            var blastLegion = game.Factions.Single(x => x.Id == PsychariumOutpost.BlastLegionId);
            return (game, outpost, blastLegion);
        }

        [Fact]
        public void NewGame_HasOutpostRuledByBlastLegion()
        {
            var (_, outpost, blastLegion) = Arrange();

            Assert.Equal("Psycharium Outpost", outpost.Name);
            Assert.Equal("Jungle", outpost.Biome);
            Assert.Equal(25, outpost.Population);
            Assert.Equal([blastLegion.Id], outpost.GetRulerIds());
            Assert.Equal(100, outpost.GetControl(blastLegion.Id));
            Assert.Equal("Blast Legion", blastLegion.Name);
            Assert.Equal(100, blastLegion.OrchidCavalryReputation);
        }

        [Fact]
        public async Task MonsterFailState_SavesPopulationLossAndLowersReputation()
        {
            var (game, outpost, blastLegion) = Arrange();
            var dice = new FakeDiceRoller(DieResult.Fail, DieResult.Fail, DieResult.MinorSuccess);
            dice.CoinFlips.Enqueue(true);
            dice.CoinFlips.Enqueue(false);

            var result = await MonsterQuest.Create("Goblin", PsychariumOutpost.Name).EvaluateFailStateAsync(game, dice);

            Assert.Contains(outpost, game.Cities);
            Assert.Equal(22, outpost.Population);
            Assert.Equal(99, blastLegion.OrchidCavalryReputation);
            Assert.Contains("The Goblin killed 3 of the Blast Legion at Psycharium Outpost.", result);
            Assert.Contains("The Orchid Cavalry's reputation with Blast Legion fell by 1.", result);
        }

        [Fact]
        public async Task MonsterFailState_BelowTen_IsNotDestroyed()
        {
            var (game, outpost, _) = Arrange();
            outpost.Population = 12;
            var dice = new FakeDiceRoller(DieResult.Fail, DieResult.Fail, DieResult.Fail, DieResult.MinorSuccess);

            await MonsterQuest.Create("Goblin", PsychariumOutpost.Name).EvaluateFailStateAsync(game, dice);

            Assert.Contains(outpost, game.Cities);
            Assert.Equal(8, outpost.Population);
        }

        [Fact]
        public async Task MonsterFailState_WipedOut_RecruitsArriveImmediately()
        {
            var (game, outpost, _) = Arrange();
            outpost.Population = 2;
            var dice = new FakeDiceRoller(DieResult.Catastrophe);
            dice.Numbers.Enqueue(17);

            var result = await MonsterQuest.Create("Goblin", PsychariumOutpost.Name).EvaluateFailStateAsync(game, dice);

            Assert.Contains(outpost, game.Cities);
            Assert.Equal(17, outpost.Population);
            Assert.Contains("The Blast Legion at Psycharium Outpost was wiped out, but 17 new recruits have arrived.", result);
            Assert.DoesNotContain("killed", result);
        }

        [Fact]
        public async Task MarauderFailState_Catastrophe_DoesNotTakeOverAndContinuesLikeFail()
        {
            var (game, outpost, blastLegion) = Arrange();
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.Fail, DieResult.MinorSuccess);
            dice.CoinFlips.Enqueue(false);

            var result = await MarauderQuest.Create("Red Riders", "Bold Leader", PsychariumOutpost.Name).EvaluateFailStateAsync(game, dice);

            Assert.Equal([blastLegion.Id], outpost.GetRulerIds());
            Assert.Equal(100, outpost.GetControl(blastLegion.Id));
            Assert.DoesNotContain(game.Factions, x => x.Name == "Red Riders");
            Assert.Equal(3, dice.Rolled.Count);
            Assert.Equal(22, outpost.Population);
            Assert.Equal(99, blastLegion.OrchidCavalryReputation);
            Assert.DoesNotContain("taken control", result);
            Assert.Contains("The Red Riders killed 3 of the Blast Legion at Psycharium Outpost.", result);
        }

        [Fact]
        public void RollNumber_StaysWithinInclusiveRange()
        {
            var roller = new OrchidCavalry.Domain.Services.DiceRoller();
            var results = Enumerable.Range(0, 2000).Select(_ => roller.RollNumber(10, 30)).ToList();

            Assert.All(results, x => Assert.InRange(x, 10, 30));
            Assert.Contains(10, results);
            Assert.Contains(30, results);
        }
    }
}
