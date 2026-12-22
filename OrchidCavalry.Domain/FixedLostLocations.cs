using OrchidCavalry.Domain.Enumerations;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Every lost location an archaeological expedition can find
    /// </summary>
    public static class FixedLostLocations
    {
        public static readonly Guid DiamondRoadId = new("8d3f6b21-5c47-4a9e-b0d8-2e71f4a6c935");
        public static readonly Guid ElefantineStreetsId = new("6d47e063-db22-4ac5-bf67-63b08472d1e2");

        public static LostLocation CreateDiamondRoad() => new(
            DiamondRoadId,
            "The Diamond Road",
            "In the era of the ancient King Bronchus, he had a road erected of brilliant stone from the capital city to the palace.  Not made of real diamond, of course.",
            Skill.Brawn,
            reputationBoost: 5,
            controlBoost: 5);

        public static LostLocation CreateElefantineStreets() => new(
            ElefantineStreetsId,
            "The Elefantine Streets",
            "Streets made of the ivory of giant prehistoric elephants.",
            Skill.Willpower,
            reputationBoost: 10,
            controlBoost: 6);

        public static List<LostLocation> CreateAll() => [CreateDiamondRoad(), CreateElefantineStreets()];

        public static LostLocation Create(Guid id) => CreateAll().Single(x => x.Id == id);
    }
}
