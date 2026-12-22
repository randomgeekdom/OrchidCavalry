namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Everything archaeological expeditions can find: every lost location and every expedition artifact
    /// </summary>
    public static class ExpeditionFinds
    {
        public static List<ExpeditionArtifact> CreateArtifacts() =>
        [
            new(FixedArtifacts.CreateThoughtHat, Enumerations.Skill.Destiny, reputationBoost: 2, controlBoost: 3),
        ];

        public static List<IExpeditionFind> CreateAll() => [.. FixedLostLocations.CreateAll(), .. CreateArtifacts()];

        public static IExpeditionFind Create(Guid id) => CreateAll().Single(x => x.Id == id);
    }
}
