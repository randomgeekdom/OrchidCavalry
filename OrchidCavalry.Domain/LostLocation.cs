using OrchidCavalry.Domain.Enumerations;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// A place lost to time, found by archaeological expeditions.  Once found it becomes a landmark near a city
    /// </summary>
    public class LostLocation : Entity, IExpeditionFind
    {
        /// <summary>
        /// Public constructor for loading JSON
        /// </summary>
        public LostLocation()
        {
            this.Name = string.Empty;
            this.Description = string.Empty;
        }

        public LostLocation(Guid id, string name, string description, Skill findSkill, int reputationBoost, int controlBoost)
        {
            this.Id = id;
            this.Name = name;
            this.Description = description;
            this.FindSkill = findSkill;
            this.ReputationBoost = reputationBoost;
            this.ControlBoost = controlBoost;
        }

        public string Name { get; set; }

        public string Description { get; set; }

        /// <summary>
        /// The skill rolled to find it, after the expedition's Sense roll
        /// </summary>
        public Skill FindSkill { get; set; }

        /// <summary>
        /// How much the sponsor's reputation with the Orchid Cavalry rises when the Cavalry finds it
        /// </summary>
        public int ReputationBoost { get; set; }

        /// <summary>
        /// How much control of the nearby city the sponsor gains when it is found
        /// </summary>
        public int ControlBoost { get; set; }
    }
}
