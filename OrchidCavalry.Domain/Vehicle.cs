namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Something a character can pilot.  Unlike an artifact it does not save its pilot from death.
    /// When its pilot dies it goes to the Cavalry's inventory (see Game.KillCharacter)
    /// </summary>
    public class Vehicle(string name, string description = "") : Entity
    {
        public string Name { get; set; } = name;

        /// <summary>
        /// Shown in the character's Inventory and the Cavalry's inventory
        /// </summary>
        public string Description { get; set; } = description;

        public override string ToString() => this.Name;
    }
}
