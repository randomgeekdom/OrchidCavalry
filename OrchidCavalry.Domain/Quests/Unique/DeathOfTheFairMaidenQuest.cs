using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;
using OrchidCavalry.Domain;

namespace OrchidCavalry.Domain.Quests.Unique
{
    public class DeathOfTheFairMaidenQuest : Quest
    {
        /// <summary>
        /// Fixed so the quest is recognized as the same unique quest across instances
        /// </summary>
        public static readonly Guid QuestId = new("c4a18e5d-7f2b-4e93-b860-2d5f9a3c71e4");

        public DeathOfTheFairMaidenQuest(string cityName) : base("Death of the Fair Maiden", $"A vassal of the Faerie Kingdom has been slain near {cityName}.  Discover what has happened.", 3, 2, 3, 6, cityName)
        {
            this.Id = QuestId;
            this.Artifacts.Add(FixedArtifacts.CreateFaerieCoat());
        }

        /// <summary>
        /// The same text in every failure case, including after the killer was found
        /// </summary>
        public override async Task<string?> EvaluateFailStateAsync(Game game, IDiceRoller diceRoller)
        {
            return await Task.Run(() => "The Fair Maiden's killer was never found.");
        }

        /// <summary>
        /// Stage 1: the party figures out who killed her (Deduction).  Stage 2: the party sees whether she can be brought back to life (Destiny)
        /// </summary>
        protected override bool EvaluatePreliminaryStages(Game game, IDiceRoller diceRoller, List<string> returnText)
        {
            return this.RollUntilSuccess(game, diceRoller, returnText, () => [Skill.Deduction]) != null
                && this.RollUntilSuccess(game, diceRoller, returnText, () => [Skill.Destiny]) != null;
        }

        /// <summary>
        /// The party brings her back to life
        /// </summary>
        public override List<QuestResolution> GetQuestResolutions(Game game)
        {
            return [
                new QuestResolution(Skill.Assist, "The Fair Maiden, though killed, destiny has decided that she was to be spared and has been miraculously been brought back to life.", "Savior of the Fair Maiden")
                ];
        }

        protected override string GetArtifactAwardText(Character character, Artifact artifact) =>
            $"As a reward {character.GetNameAndRank()} has been given a Faerie Coat";
    }
}
