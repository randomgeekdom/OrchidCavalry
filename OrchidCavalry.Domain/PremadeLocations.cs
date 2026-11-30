namespace OrchidCavalry.Domain
{
    /// <summary>
    /// The locations (and the factions that rule them) that exist at the start of every new game
    /// </summary>
    public static class PremadeLocations
    {
        public static void AddTo(Game game)
        {
            PsychariumOutpost.AddTo(game);
        }
    }
}
