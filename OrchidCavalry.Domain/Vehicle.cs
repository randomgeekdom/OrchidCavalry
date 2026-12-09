namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Something a character can pilot.  Unlike an artifact it does not save its pilot from death.
    /// When its pilot dies it passes to another member (see Game.KillCharacter)
    /// </summary>
    public class Vehicle(string name, string description = "") : Entity
    {
        public string Name { get; set; } = name;

        /// <summary>
        /// Shown in the character's Inventory
        /// </summary>
        public string Description { get; set; } = description;

        public override string ToString() => this.Name;
    }
}
