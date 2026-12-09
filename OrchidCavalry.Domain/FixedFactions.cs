namespace OrchidCavalry.Domain
{
    /// <summary>
    /// The factions that exist at the start of every new game
    /// </summary>
    public static class FixedFactions
    {
        public static readonly Guid OrderOfFireId = new("5d0b7a0e-3f5c-4c0b-9d55-2a6e8f1b7c34");
        public static readonly Guid NecromanticLeagueId = new("8a3e5f21-c94d-4b7a-a6e0-3d1f7b9c4e58");
        public static readonly Guid CatharsisOutcastsId = new("b71d4a06-e3c5-4f92-8d1b-5a0e9c6f2b43");
        public static readonly Guid MemorandaId = new("2f8c6e1a-7b45-4d93-a0c2-e9b3f5d17a64");

        public static List<Faction> Create()
        {
            return [
                new Faction("Order of Fire", 4) { Id = OrderOfFireId },
                new Faction("The Necromantic League", 12) { Id = NecromanticLeagueId },
                new Faction("The Catharsis Outcasts", 4) { Id = CatharsisOutcastsId },
                new Faction("The Memoranda", 12) { Id = MemorandaId }
                ];
        }
    }
}
