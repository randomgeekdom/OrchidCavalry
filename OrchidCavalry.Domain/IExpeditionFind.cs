using OrchidCavalry.Domain.Enumerations;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Something an archaeological expedition can find: a lost location or an expedition artifact
    /// </summary>
    public interface IExpeditionFind
    {
        Guid Id { get; }

        string Name { get; }

        /// <summary>
        /// The skill rolled to find it, after the expedition's Sense roll
        /// </summary>
        Skill FindSkill { get; }

        /// <summary>
        /// How much the sponsor's reputation with the Orchid Cavalry rises when the Cavalry finds it
        /// </summary>
        int ReputationBoost { get; }

        /// <summary>
        /// How much control of the nearby city the sponsor gains when it is found
        /// </summary>
        int ControlBoost { get; }
    }
}
