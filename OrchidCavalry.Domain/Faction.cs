using OrchidCavalry.Domain;

namespace OrchidCavalry.Domain
{
    public class Faction(string name, int orchidCavalryReputation) : Entity
    {
        public string Name { get; set; } = name;
        public int OrchidCavalryReputation { get; set; } = orchidCavalryReputation;

        /// <summary>
        /// Artifacts the faction holds, such as an expedition artifact found while the Cavalry was not there
        /// </summary>
        public List<Artifact> Artifacts { get; set; } = [];

        public override string ToString()
        {
            return Name;
        }
    }
}