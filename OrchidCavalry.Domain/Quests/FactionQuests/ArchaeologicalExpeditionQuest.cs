using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Domain.Quests.FactionQuests
{
    /// <summary>
    /// A faction sponsors an expedition to find a lost location or an expedition artifact near a city.  What it seeks is hidden from the player.
    /// The party must pass a Sense roll, then the find's own roll.
    /// Left unattended, a coin flip decides whether it finds it anyway (no alert either way).
    /// </summary>
    public class ArchaeologicalExpeditionQuest(Guid sponsorFactionId, string sponsorName, Guid findId, string cityName)
        : FactionQuest(QuestTitle, CreateDescription(sponsorName, cityName), 4, 4, 2, 4, cityName, sponsorFactionId)
    {
        public const string QuestTitle = "Archaeological Expedition";

        public const string FailureText = "The Orchid Cavalry has failed in its expedition.";

        public string SponsorName { get; set; } = sponsorName;

        /// <summary>
        /// What the expedition seeks (a lost location or an expedition artifact).  Hidden from the player
        /// </summary>
        public Guid FindId { get; set; } = findId;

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
                    // Unattended: a coin flip decides it, silently.  Success finds it without any reputation; an artifact stays with the sponsor
                    if (diceRoller.FlipCoin())
                    {
                        this.Discover(game, diceRoller);
                        if (ExpeditionFinds.Create(this.FindId) is ExpeditionArtifact expeditionArtifact)
                        {
                            game.Factions.First(x => x.Id == this.SponsorFactionId).Artifacts.Add(expeditionArtifact.CreateArtifact());
                        }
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
            var find = ExpeditionFinds.Create(this.FindId);

            // The sponsor gains the reputation instead of the city's ruler
            void Reward(IDiceRoller diceRoller)
            {
                this.Discover(game, diceRoller);
                game.AddToFactionReputation(this.SponsorFactionId, find.ReputationBoost);
            }

            if (find is ExpeditionArtifact expeditionArtifact)
            {
                // The character who made the winning roll receives the artifact
                return
                [
                    new QuestResolution(find.FindSkill, $"The expedition near {this.CityName} has located a lost artifact: {find.Name}", $"Discoverer of {find.Name}", 0, Reward, (winner, _) =>
                    {
                        winner.AddArtifact(expeditionArtifact.CreateArtifact());
                        return $"As a reward {winner.GetNameAndRank()} has received {find.Name}.";
                    })
                ];
            }

            return
            [
                new QuestResolution(find.FindSkill, $"The expedition has uncovered an ancient landmark: {find.Name}.", $"Discoverer of {find.Name}", 0, Reward)
            ];
        }

        /// <summary>
        /// The find is no longer findable and the sponsor gains its control of the city (rejoining the city if it had left).
        /// A lost location also becomes a landmark near the city
        /// </summary>
        private void Discover(Game game, IDiceRoller diceRoller)
        {
            var find = ExpeditionFinds.Create(this.FindId);
            var city = game.GetCityByName(this.CityName);

            if (find is LostLocation lostLocation)
            {
                city.Landmarks.Add(lostLocation);
                game.FoundLostLocationIds.Add(lostLocation.Id);
            }
            else
            {
                game.FoundExpeditionArtifactIds.Add(find.Id);
            }

            city.GainControl(this.SponsorFactionId, find.ControlBoost, diceRoller);
        }
    }
}
