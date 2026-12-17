namespace OrchidCavalry.Domain.Quests.FactionQuests
{
    /// <summary>
    /// A quest sponsored by a faction.  Faction quests only use existing cities and factions: they never create them
    /// </summary>
    public abstract class FactionQuest(string title, string description, int expiration, int resolutionTime, int requiredNumberOfCharacters, int maxNumberOfCharacters, string cityName, Guid sponsorFactionId)
        : Quest(title, description, expiration, resolutionTime, requiredNumberOfCharacters, maxNumberOfCharacters, cityName)
    {
        /// <summary>
        /// The faction sponsoring the quest
        /// </summary>
        public Guid SponsorFactionId { get; set; } = sponsorFactionId;
    }
}
