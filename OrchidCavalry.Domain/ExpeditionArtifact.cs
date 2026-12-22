using OrchidCavalry.Domain.Enumerations;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// An artifact that only archaeological expeditions can find.  The Cavalry's winner receives it; found unattended, the sponsor keeps it
    /// </summary>
    public class ExpeditionArtifact(Func<Artifact> createArtifact, Skill findSkill, int reputationBoost, int controlBoost) : IExpeditionFind
    {
        private readonly Artifact artifact = createArtifact();

        public Guid Id => this.artifact.Id;

        public string Name => this.artifact.Name;

        public Skill FindSkill { get; } = findSkill;

        public int ReputationBoost { get; } = reputationBoost;

        public int ControlBoost { get; } = controlBoost;

        /// <summary>
        /// A new copy of the artifact itself, for whoever ends up holding it
        /// </summary>
        public Artifact CreateArtifact() => createArtifact();
    }
}
