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
        /// When a quest starts with its pilot on it, the quest's time to resolution drops by 1 (see Quest.Start)
        /// </summary>
        public static Vehicle CreateDryadExpress() =>
            new("The Dryad Express", "An airship. When a quest starts with the pilot on it, the quest resolves 1 turn sooner.") { Id = DryadExpressId };
    }
}
