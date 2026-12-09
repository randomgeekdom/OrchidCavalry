using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.ValueTypes;

namespace OrchidCavalry.Domain
{
    public class Character(string firstName, string lastName) : Entity
    {
        private const string CommanderTitle = "Orchid Cavalry Commander";

        public List<Artifact> Artifacts { get; set; } = [];

        public int Defeats { get; set; } = 0;

        public string FirstName { get; set; } = firstName;

        public bool IsDeployed { get; set; } = false;

        public string LastName { get; set; } = lastName;

        public List<CharacterSkill> Skills { get; set; } = [];

        /// <summary>
        /// The vehicles this character pilots
        /// </summary>
        public List<Vehicle> Vehicles { get; set; } = [];

        public List<string> Titles { get; set; } = [];

        public int Victories { get; set; } = 0;

        public void AddArtifact(Artifact artifact)
        {
            if (!Artifacts.Contains(artifact))
            {
                Artifacts.Add(artifact);
            }
        }

        public void AddVehicle(Vehicle vehicle)
        {
            if (!Vehicles.Contains(vehicle))
            {
                Vehicles.Add(vehicle);
            }
        }

        public int AddDefeat() => ++this.Defeats;

        public void AddTitle(string title)
        {
            if (!string.IsNullOrWhiteSpace(title) && !Titles.Contains(title))
            {
                Titles.Add(title);
            }
        }

        public int AddVictory() => ++this.Victories;

        public void DebilitateRandomCharacterSkill()
        {
            var randomSkill = Skills.OrderBy(x => Guid.NewGuid()).First();
            if (randomSkill.IsEnhanced)
            {
                randomSkill.IsEnhanced = false;
            }
            else
            {
                randomSkill.IsDebilitated = true;
            }
        }

        public void EnhanceRandomCharacterSkill()
        {
            var randomSkill = Skills.OrderBy(x => Guid.NewGuid()).First();
            if (randomSkill.IsDebilitated)
            {
                randomSkill.IsDebilitated = false;
            }
            else
            {
                randomSkill.IsEnhanced = true;
            }
        }

        public string GetName() => $"{FirstName} {LastName}";

        public bool HasArtifacts() => this.Artifacts.Count > 0;

        /// <summary>
        /// Remove a random artifact from the character
        /// </summary>
        /// <returns>The lost artifact, or null if the character had none</returns>
        public Artifact? LoseRandomArtifact()
        {
            var artifact = Artifacts.OrderBy(x => Guid.NewGuid()).FirstOrDefault();
            if (artifact != null)
            {
                Artifacts.Remove(artifact);
            }

            return artifact;
        }

        public string GetNameAndRank() => $"{this.GetRank()} {this.GetName()}";

        public string GetRank()
        {
            if (IsCommander())
            {
                return "Commander";
            }

            return Enum.GetValues<Rank>().Where(x => Victories > ((int)x) * (3 + (int)x)).OrderByDescending(x => x).FirstOrDefault().ToString();
        }

        /// <summary>
        /// A number for comparing ranks: higher is a higher rank.  The Commander is always the highest
        /// </summary>
        public int GetRankOrder()
        {
            if (IsCommander())
            {
                return int.MaxValue;
            }

            return (int)Enum.GetValues<Rank>().Where(x => Victories > ((int)x) * (3 + (int)x)).OrderByDescending(x => x).FirstOrDefault();
        }

        public bool IsCommander()
        {
            return this.Titles.Contains(CommanderTitle);
        }

        public void MakeCommander()
        {
            if (IsCommander())
                return;

            Titles.Add(CommanderTitle);
        }

        public override string ToString()
        {
            return this.GetNameAndRank();
        }

        public CharacterSkill UpdateCharacterSkillValue(Skill Skill, int value)
        {
            var characterSkill = Skills.FirstOrDefault(x => x.Skill == Skill);
            if (characterSkill == null)
            {
                characterSkill = new CharacterSkill(Skill, 0);
                Skills.Add(characterSkill);
            }

            characterSkill.IncreaseValue(value);

            // If sum of Skills is greater than 35 need to lower a Skill
            while (Skills.Sum(x => x.Value) > 35)
            {
                Skills.OrderBy(x => Guid.NewGuid()).First().IncreaseValue(-1);
            }

            return characterSkill;
        }
    }
}