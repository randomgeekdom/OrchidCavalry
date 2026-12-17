namespace OrchidCavalry.Domain
{
    /// <summary>
    /// How much of a city a faction controls, in percent
    /// </summary>
    public class FactionControl
    {
        /// <summary>
        /// Public constructor for loading JSON
        /// </summary>
        public FactionControl()
        { }

        public FactionControl(Guid factionId, int control)
        {
            this.FactionId = factionId;
            this.Control = control;
        }

        public Guid FactionId { get; set; }

        public int Control { get; set; }
    }
}
