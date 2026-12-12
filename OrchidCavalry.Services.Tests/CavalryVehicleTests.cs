using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Services;
using Newtonsoft.Json;

namespace OrchidCavalry.Services.Tests
{
    public class CavalryVehicleTests
    {
        private class PlainQuest() : Quest("Plain Quest", "A test quest", 3, 2, 1, 3, "TestCity")
        {
            public override Task<string?> EvaluateFailStateAsync(Game game, IDiceRoller diceRoller) => Task.FromResult<string?>(null);

            public override List<QuestResolution> GetQuestResolutions(Game game) =>
                [new QuestResolution(Skill.Melee, "The test quest was won.", "Tester")];
        }

        private static (Game game, Character mark, Character other, Vehicle airship) Arrange()
        {
            var game = new Game();
            var mark = MarkCaller.Create();
            var other = new Character("Other", "Member");
            game.AddCharacter(mark);
            game.AddCharacter(other);
            return (game, mark, other, mark.Vehicles.Single());
        }

        [Fact]
        public void SendVehicleToCavalry_MovesItToTheCavalrysInventory()
        {
            var (game, mark, _, airship) = Arrange();

            Assert.True(game.SendVehicleToCavalry(mark, airship));

            Assert.Empty(mark.Vehicles);
            Assert.Same(airship, Assert.Single(game.CavalryVehicles));
        }

        [Fact]
        public void GiveVehicle_FromCavalry_GoesToCharacter()
        {
            var (game, mark, other, airship) = Arrange();
            game.SendVehicleToCavalry(mark, airship);

            Assert.True(game.GiveVehicle(airship, other));

            Assert.Empty(game.CavalryVehicles);
            Assert.Same(airship, Assert.Single(other.Vehicles));
        }

        [Fact]
        public void GiveVehicle_FromAnotherCharacter_MovesIt()
        {
            var (game, mark, other, airship) = Arrange();

            Assert.True(game.GiveVehicle(airship, other));

            Assert.Empty(mark.Vehicles);
            Assert.Same(airship, Assert.Single(other.Vehicles));
            Assert.Empty(game.CavalryVehicles);
        }

        [Fact]
        public void AssignedToQuestDuringPrep_CanStillGiveAndTake()
        {
            var (game, mark, other, airship) = Arrange();
            var quest = new PlainQuest();
            game.AddQuest(quest);
            quest.AssignCharacter(quest.CharacterSlots[0], mark);
            quest.AssignCharacter(quest.CharacterSlots[1], other);

            Assert.True(game.GiveVehicle(airship, other));
            Assert.True(game.SendVehicleToCavalry(other, airship));
            Assert.True(game.GiveVehicle(airship, mark));
        }

        [Fact]
        public void OnStartedQuest_CannotGiveOrTake()
        {
            var (game, mark, other, airship) = Arrange();
            var quest = new PlainQuest();
            game.AddQuest(quest);
            quest.AssignCharacter(quest.CharacterSlots[0], mark);
            quest.Start();

            Assert.False(game.CanCharacterMoveVehicles(mark));
            Assert.False(game.SendVehicleToCavalry(mark, airship));
            Assert.False(game.GiveVehicle(airship, other));
            Assert.Same(airship, Assert.Single(mark.Vehicles));
        }

        [Fact]
        public void OnStartedQuest_CannotReceive()
        {
            var (game, mark, other, airship) = Arrange();
            var quest = new PlainQuest();
            game.AddQuest(quest);
            quest.AssignCharacter(quest.CharacterSlots[0], other);
            quest.Start();

            Assert.False(game.GiveVehicle(airship, other));
            game.SendVehicleToCavalry(mark, airship);
            Assert.False(game.GiveVehicle(airship, other));
            Assert.Single(game.CavalryVehicles);
        }

        [Fact]
        public void RefreshFixedContent_UpdatesOldDescriptions()
        {
            var (game, mark, _, airship) = Arrange();
            airship.Description = "An old description.";
            var book = FixedArtifacts.CreateBookOfDuress();
            book.Description = "";
            game.LostArtifacts.Add(book);

            game.RefreshFixedContent();

            Assert.Equal(FixedVehicles.CreateDryadExpress().Description, airship.Description);
            Assert.Equal(FixedArtifacts.CreateBookOfDuress().Description, book.Description);
        }

        [Fact]
        public void CavalryVehicles_SurviveSaveAndLoad()
        {
            var (game, mark, _, airship) = Arrange();
            game.SendVehicleToCavalry(mark, airship);

            var settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto };
            var loaded = JsonConvert.DeserializeObject<Game>(JsonConvert.SerializeObject(game, settings), settings)!;

            Assert.Equal(FixedVehicles.DryadExpressId, Assert.Single(loaded.CavalryVehicles).Id);
        }
    }
}
