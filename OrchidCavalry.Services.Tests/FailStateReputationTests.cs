using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Quests.Unique;

namespace OrchidCavalry.Services.Tests
{
    public class FailStateReputationTests
    {
        private static (Game game, Faction faction, City city) Arrange(int reputation = 10)
        {
            var game = new Game();
            var faction = game.AddFaction("CityFaction");
            faction.OrchidCavalryReputation = reputation;
            var city = game.AddNewCity("TestCity", faction.Id, "Plain");
            city.Population = 500;
            return (game, faction, city);
        }

        [Fact]
        public async Task MonsterFailState_FailRolls_LoseReputationOnCoinFlip()
        {
            var (game, faction, _) = Arrange();
            var dice = new FakeDiceRoller(DieResult.Fail, DieResult.Fail, DieResult.Fail, DieResult.MinorSuccess);
            dice.CoinFlips.Enqueue(true);
            dice.CoinFlips.Enqueue(false);
            dice.CoinFlips.Enqueue(true);

            var result = await MonsterQuest.Create("Goblin", "TestCity").EvaluateFailStateAsync(game, dice);

            Assert.Equal(8, faction.OrchidCavalryReputation);
            Assert.Contains("The Orchid Cavalry's reputation with CityFaction fell by 2.", result);
        }

        [Fact]
        public async Task MonsterFailState_Catastrophe_AlwaysLosesOneWithoutCoinFlip()
        {
            var (game, faction, _) = Arrange();
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess);
            dice.CoinFlips.Enqueue(false);

            await MonsterQuest.Create("Goblin", "TestCity").EvaluateFailStateAsync(game, dice);

            Assert.Equal(9, faction.OrchidCavalryReputation);
            Assert.Single(dice.CoinFlips);
        }

        [Fact]
        public async Task MonsterFailState_MinorSuccess_CostsNoReputationAndAddsNoText()
        {
            var (game, faction, _) = Arrange();
            var dice = new FakeDiceRoller(DieResult.MinorSuccess);

            var result = await MonsterQuest.Create("Goblin", "TestCity").EvaluateFailStateAsync(game, dice);

            Assert.Equal(10, faction.OrchidCavalryReputation);
            Assert.DoesNotContain("reputation", result);
        }

        [Fact]
        public async Task MonsterFailState_ReputationNeverDropsBelowZero()
        {
            var (game, faction, _) = Arrange(reputation: 1);
            var dice = new FakeDiceRoller(DieResult.Fail, DieResult.Fail, DieResult.Catastrophe, DieResult.MinorSuccess);

            var result = await MonsterQuest.Create("Goblin", "TestCity").EvaluateFailStateAsync(game, dice);

            Assert.Equal(0, faction.OrchidCavalryReputation);
            Assert.Contains("fell by 1.", result);
        }

        [Fact]
        public async Task MonsterFailState_AtZeroReputation_AddsNoText()
        {
            var (game, faction, _) = Arrange(reputation: 0);
            var dice = new FakeDiceRoller(DieResult.Catastrophe, DieResult.MinorSuccess);

            var result = await MonsterQuest.Create("Goblin", "TestCity").EvaluateFailStateAsync(game, dice);

            Assert.Equal(0, faction.OrchidCavalryReputation);
            Assert.DoesNotContain("reputation", result);
        }

        [Fact]
        public async Task MarauderFailState_Takeover_FormerRulerLosesReputation()
        {
            var (game, faction, city) = Arrange();
            var dice = new FakeDiceRoller(DieResult.Fail, DieResult.Catastrophe);

            var result = await MarauderQuest.Create("Red Riders", "Bold Leader", "TestCity").EvaluateFailStateAsync(game, dice);

            Assert.Equal(8, faction.OrchidCavalryReputation);
            var band = Assert.Single(game.Factions, x => x.Name == "Red Riders");
            Assert.Equal(band.Id, city.RulingFactionId);
            Assert.Equal(0, band.OrchidCavalryReputation);
            Assert.Contains("The Orchid Cavalry's reputation with CityFaction fell by 2.", result);
        }

        [Fact]
        public async Task NoDiceFailStates_CostNoReputation()
        {
            var (game, faction, _) = Arrange();
            var dice = new FakeDiceRoller(DieResult.Catastrophe);

            await new BitzDenniganQuest("TestCity").EvaluateFailStateAsync(game, dice);
            await new FungalsaurQuest("TestCity").EvaluateFailStateAsync(game, dice);

            Assert.Equal(10, faction.OrchidCavalryReputation);
        }
    }
}
