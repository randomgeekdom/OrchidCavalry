using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Services;

namespace OrchidCavalry.Domain.Quests
{
    public class QuestResolution(Skill skill, string successText, string victoryTitle, int cityReputationModifier = 1, Action<IDiceRoller>? extraAction = null, Func<Character, IDiceRoller, string?>? winnerAction = null)
    {
        /// <summary>
        /// Applied to the character who won the quest; any text returned follows the success text
        /// </summary>
        public Func<Character, IDiceRoller, string?>? WinnerAction { get; } = winnerAction;
        public Skill Skill { get; } = skill;
        public string SuccessText { get; } = successText;
        public string VictoryTitle { get; } = victoryTitle;
        public int CityReputationModifier { get; } = cityReputationModifier;
        public Action<IDiceRoller>? ExtraAction { get; } = extraAction;
    }
}