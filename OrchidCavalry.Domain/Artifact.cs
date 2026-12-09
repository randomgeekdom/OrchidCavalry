using OrchidCavalry.Domain;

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

        public override string ToString() => this.Name;
    }
}
