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

        public static readonly Guid FaerieCoatId = new("3b7e9c42-5d18-4f0a-a6e3-91c2d8f4b057");

        /// <summary>
        /// The Faerie Coat.  Awarded by the Death of the Fair Maiden quest
        /// </summary>
        public static Artifact CreateFaerieCoat() => new("Faerie Coat", "Glittering coat belonging to one of the fair folk.") { Id = FaerieCoatId };

        public static readonly Guid ThoughtHatId = new("3c7de140-bb54-4177-859d-e684fb7453aa");

        /// <summary>
        /// The Thought Hat.  An expedition artifact: +1 Knowledge while held
        /// </summary>
        public static Artifact CreateThoughtHat() => new("The Thought Hat", "A simple hat that makes one look more intellectual.") { Id = ThoughtHatId, BonusSkill = Enumerations.Skill.Knowledge };
    }
}
