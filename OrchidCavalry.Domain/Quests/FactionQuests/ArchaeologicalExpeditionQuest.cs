using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Domain.Quests.FactionQuests
{
    /// <summary>
    /// A faction sponsors an expedition to find a lost location near a city.  What it seeks is hidden from the player.
    /// The party must pass a Sense roll, then the lost location's own roll.
    /// Left unattended, a coin flip decides whether it finds the location anyway (no alert either way).
    /// </summary>
    public class ArchaeologicalExpeditionQuest(Guid sponsorFactionId, string sponsorName, Guid lostLocationId, string cityName)
        : FactionQuest(QuestTitle, CreateDescription(sponsorName, cityName), 4, 4, 2, 4, cityName, sponsorFactionId)
    {
        public const string QuestTitle = "Archaeological Expedition";

        public const string FailureText = "The Orchid Cavalry has failed in its expedition.";

        public string SponsorName { get; set; } = sponsorName;

        /// <summary>
        /// What the expedition seeks.  Hidden from the player
        /// </summary>
        public Guid LostLocationId { get; set; } = lostLocationId;

        private static string CreateDescription(string sponsorName, string cityName) => $"{sponsorName} is sponsoring an archaeological expedition near {cityName}.";

        /// <summary>
        /// The expedition's city is gone: it carries on near the city founded in its place
        /// </summary>
        public void MoveToCity(string cityName)
        {
            this.CityName = cityName;
            this.Description = CreateDescription(this.SponsorName, cityName);
        }

        public override async Task<string?> EvaluateFailStateAsync(Game game, IDiceRoller diceRoller)
        {
            return await Task.Run(() =>
            {
                if (!this.HasStarted)
                {
                    // Unattended: a coin flip decides it, silently.  Success finds the location without any reputation
                    if (diceRoller.FlipCoin())
                    {
                        this.Discover(game, diceRoller);
                    }

                    return (string?)null;
                }

                // The Cavalry's party was lost: each Fail roll coin-flips -1 reputation with the sponsor, each Catastrophe -1
                var returnText = new List<string> { FailureText };
                var reputationLost = this.QuestRolls.Count(x => IsFailStateReputationLost(x, diceRoller));
                LoseFailStateReputation(game, this.SponsorFactionId, reputationLost, returnText);
                return string.Join(" ", returnText);
            });
        }

        /// <summary>
        /// The party must first sense where to dig
        /// </summary>
        protected override bool EvaluatePreliminaryStages(Game game, IDiceRoller diceRoller, List<string> returnText)
        {
            return this.RollUntilSuccess(game, diceRoller, returnText, () => [Skill.Sense]) != null;
        }

        public override List<QuestResolution> GetQuestResolutions(Game game)
        {
            var lostLocation = FixedLostLocations.Create(this.LostLocationId);

            return
            [
                // The sponsor gains the reputation instead of the city's ruler
                new QuestResolution(lostLocation.FindSkill, $"The expedition has uncovered an ancient landmark: {lostLocation.Name}.", $"Discoverer of {lostLocation.Name}", 0, diceRoller =>
                {
                    this.Discover(game, diceRoller);
                    game.AddToFactionReputation(this.SponsorFactionId, lostLocation.ReputationBoost);
                })
            ];
        }

        /// <summary>
        /// The lost location becomes a landmark near the city and the sponsor gains its control of the city (rejoining the city if it had left)
        /// </summary>
        private void Discover(Game game, IDiceRoller diceRoller)
        {
            var lostLocation = FixedLostLocations.Create(this.LostLocationId);
            var city = game.GetCityByName(this.CityName);

            city.Landmarks.Add(lostLocation);
            game.FoundLostLocationIds.Add(lostLocation.Id);
            city.GainControl(this.SponsorFactionId, lostLocation.ControlBoost, diceRoller);
        }
    }
}
