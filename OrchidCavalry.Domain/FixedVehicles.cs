namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Vehicles that exist in every game
    /// </summary>
    public static class FixedVehicles
    {
        public static readonly Guid DryadExpressId = new("6a1f3c8e-94d2-4b57-a0e6-2c7d9b4f1e83");

        /// <summary>
        /// The Dryad Express, an airship.  Mark Caller brings it when he joins.
        /// The first time its pilot is assigned to a quest, the quest's countdown drops by 1 (see Quest.AssignCharacter)
        /// </summary>
        public static Vehicle CreateDryadExpress() =>
            new("The Dryad Express", "An airship. When the pilot is first assigned to a quest, the quest's countdown drops by 1.") { Id = DryadExpressId };
    }
}
