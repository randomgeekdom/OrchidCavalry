using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Something a character can collect.  When a character carrying artifacts would die, they lose one instead.
    /// </summary>
    public class Artifact(string name, string description = "") : Entity
    {
        public string Name { get; set; } = name;

        /// <summary>
        /// Shown in the character's Inventory
        /// </summary>
        public string Description { get; set; } = description;

        /// <summary>
        /// A skill the holder gets +1 in while they hold this artifact (never past the maximum of 6), or null for none
        /// </summary>
        public Skill? BonusSkill { get; set; }

        public override string ToString() => this.Name;
    }
}
