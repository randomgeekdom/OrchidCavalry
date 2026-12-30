using OrchidCavalry.Domain.Services;
using OrchidCavalry.Domain;

namespace OrchidCavalry.Services
{
    /// <summary>
    /// The Gameplay service is the primary driver of Orchid Cavalary.  It determines all the steps that occur when a turn is taken.
    /// </summary>
    /// <param name="characterService">The character service for generating new characters</param>
    /// <param name="diceRoller">Dice roller for skill checks</param>
    /// <param name="questService">The service for generating quests</param>
    /// <param name="cityService">The service for growing city populations</param>
    public class GameplayService(ICharacterService characterService, IDiceRoller diceRoller, IQuestService questService, ICityService cityService) : IGameplayService
    {
        private readonly ICharacterService characterService = characterService;
        private readonly ICityService cityService = cityService;

        private readonly IDiceRoller diceRoller = diceRoller;
        private readonly IQuestService questService = questService;
        private readonly Random random = new();

        /// <summary>
        /// What occurs when the player hits the "Next Turn" button.
        /// </summary>
        /// <param name="game">The game state</param>
        /// <returns>awaitable task</returns>
        public async Task NextTurnAsync(Game game)
        {
            // The sandbox never ends, so a turn simply advances the clock
            game.TurnCount++;

            // Cities grow before quests resolve
            await this.cityService.IncreasePopulationAsync(game.Cities);

            // Loop through quests and evaluate them
            foreach (var quest in game.Quests.ToList())
            {
                // An earlier quest this turn may have destroyed this one's city, ending it
                if (!game.Quests.Contains(quest))
                {
                    continue;
                }

                var alert = await quest.EvaluateQuestAsync(game, this.diceRoller);
                if (alert != null)
                {
                    game.AddAlert("Quest Ended", alert);
                }

                // Before any new city is founded, in case it reuses the destroyed city's name
                game.EndQuestsInDestroyedCities();

                // A destroyed city with an expedition near it is replaced by a newly founded one
                await this.cityService.ReplaceDestroyedExpeditionCitiesAsync(game);
            }

            FatherSamson.JoinIfReady(game);
            AbdulahiSable.JoinIfReady(game);
            AngelBane.JoinIfReady(game);
            MarkCaller.JoinIfReady(game);

            // Generate quests to be taken
            await this.questService.GenerateQuestsAsync(game);

            await RecruitConscriptsIfNecessaryAsync(game);
            await ReplaceCommanderIfNecessaryAsync(game);
        }

        /// <summary>
        /// If there are less than 8 characters, conscript from the "Island"
        /// </summary>
        /// <param name="game">The game state</param>
        /// <returns>awaitable task</returns>
        private async Task RecruitConscriptsIfNecessaryAsync(Game game)
        {
            await Task.Run(() =>
            {
                if (game.Characters.Count < 8)
                {
                    var numberOfConscripts = this.random.Next(2, 4);
                    var conscripts = new List<Character>();
                    for (int i = 0; i < numberOfConscripts; i++)
                    {
                        var character = this.characterService.GenerateCharacter();
                        conscripts.Add(character);
                        game.Characters.Add(character);
                    }

                    var alertText = $"Due to the lack of members, you have conscripted {conscripts.Count} people into the Orchid Cavalry from the civilian population of Orchid Island: {string.Join(", ", conscripts.Select(x => x.GetName()))}";
                    game.Alerts.Add(new Alert("Civilians Conscripted", alertText));
                }
            });
        }

        private async Task ReplaceCommanderIfNecessaryAsync(Game game)
        {
            await Task.Run(() =>
            {
                if (game.Commander == null || !game.Characters.Contains(game.Commander))
                {
                    var previousCommander = game.Commander;
                    game.Commander = game.ReplaceLeader();
                    if (game.Commander == null)
                    {
                        game.Alerts.Add(new Alert("A New Commander", $"Having lost Commander {previousCommander?.GetName()}, no members remain to lead the Orchid Cavalry."));
                    }
                    else
                    {
                        game.Alerts.Add(new Alert("A New Commander", $"Having lost Commander {previousCommander?.GetName()}, a new commander has taking leadership of the Orchid Cavalry: {game.Commander.GetNameAndRank()}"));
                        game.Commander.MakeCommander();
                    }
                }
            });
        }
    }
}