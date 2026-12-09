namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Artifacts that exist in every game
    /// </summary>
    public static class FixedArtifacts
    {
        public static readonly Guid BookOfDuressId = new("8d2f5a71-c3e9-4b60-9f14-6e0a7b3d5c28");

        /// <summary>
        /// The Book of Duress.  Angel Bane carries it when they join
        /// </summary>
        public static Artifact CreateBookOfDuress() => new("The Book of Duress", "A book bound in red leather.  Something strange with it.") { Id = BookOfDuressId };
    }
}
