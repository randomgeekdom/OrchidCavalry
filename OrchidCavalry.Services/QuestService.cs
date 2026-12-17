using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Quests.FactionQuests;
using OrchidCavalry.Domain.Services;
using OrchidCavalry.Domain;
using Rollbard.Library.Rollers.Interfaces;

namespace OrchidCavalry.Services
{
    /// <summary>
    /// The quest service generates quests for characters to go on
    /// </summary>
    public class QuestService(IMonsterRoller monsterRoller, ICityService cityService, IDiceRoller diceRoller, INameRoller nameRoller, IFactionRoller factionRoller, IUniqueQuestRetriever uniqueQuestRetriever) : IQuestService
    {
        private readonly ICityService cityService = cityService;
        private readonly IDiceRoller diceRoller = diceRoller;
        private readonly IFactionRoller factionRoller = factionRoller;
        private readonly IMonsterRoller monsterRoller = monsterRoller;
        private readonly INameRoller nameRoller = nameRoller;
        private readonly IUniqueQuestRetriever uniqueQuestRetriever = uniqueQuestRetriever;

        public async Task GenerateQuestsAsync(Game game)
        {
            while (game.GetNumberOfAvailableQuestSlots() < game.GetNumberOfUndeployedCharacters())
            {
                var city = await this.cityService.GetUnthreatenedRandomCityAsync(game);

                if (diceRoller.Roll() >= Domain.Enumerations.DieResult.Success)
                {
                    var uniqueQuest = await this.uniqueQuestRetriever.GetUniqueQuestAsync(game, city);
                    if (uniqueQuest != null)
                    {
                        game.AddQuest(uniqueQuest);
                    }
                }

                if (diceRoller.Roll() >= Domain.Enumerations.DieResult.Success)
                {
                    game.AddQuest(MonsterQuest.Create(this.monsterRoller.Get(), city.Name));
                }

                if (diceRoller.Roll() >= Domain.Enumerations.DieResult.Success)
                {
                    game.AddQuest(MarauderQuest.Create(this.factionRoller.Get(),
                        $"{this.nameRoller.GetFirstName()} {this.nameRoller.GetLastName()}", city.Name));
                }

                if (diceRoller.Roll() >= Domain.Enumerations.DieResult.Success)
                {
                    var expedition = this.CreateArchaeologicalExpedition(game);
                    if (expedition != null)
                    {
                        game.AddQuest(expedition);
                    }
                }
            }
        }

        /// <summary>
        /// An expedition seeks a random findable lost location near a random city (cities tied for the fewest landmarks count double),
        /// sponsored by a random faction in that city.  Returns null when nothing is left to find
        /// </summary>
        public ArchaeologicalExpeditionQuest? CreateArchaeologicalExpedition(Game game)
        {
            var findables = game.GetFindableLostLocations();
            if (findables.Count == 0 || game.Cities.Count == 0)
            {
                return null;
            }

            var lostLocation = findables[this.diceRoller.RollNumber(0, findables.Count - 1)];

            var fewestLandmarks = game.Cities.Min(x => x.Landmarks.Count);
            var weightedCities = game.Cities.SelectMany(x => Enumerable.Repeat(x, x.Landmarks.Count == fewestLandmarks ? 2 : 1)).ToList();
            var city = weightedCities[this.diceRoller.RollNumber(0, weightedCities.Count - 1)];

            var sponsorId = city.FactionControls[this.diceRoller.RollNumber(0, city.FactionControls.Count - 1)].FactionId;
            var sponsor = game.Factions.First(x => x.Id == sponsorId);

            return new ArchaeologicalExpeditionQuest(sponsor.Id, sponsor.Name, lostLocation.Id, city.Name);
        }
    }
}