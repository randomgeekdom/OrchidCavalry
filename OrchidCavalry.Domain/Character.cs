using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;
using OrchidCavalry.Domain.ValueTypes;

namespace OrchidCavalry.Domain
{
    public class Character(string firstName, string lastName) : Entity
    {
        private const string CommanderTitle = "Orchid Cavalry Commander";

        /// <summary>
        /// The highest value a skill can have (enforced by SkillValue)
        /// </summary>
        private const int MaximumSkillValue = 6;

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

        /// <summary>
        /// Give the character skill points one at a time, each to a random skill (a skill can receive several).
        /// Skills already at the maximum of 6 are skipped so the point goes to a different skill.
        /// </summary>
        /// <param name="points">How many skill points to spread</param>
        /// <param name="diceRoller">Dice roller for picking each skill</param>
        public void AddRandomSkillPoints(int points, IDiceRoller diceRoller)
        {
            for (int i = 0; i < points; i++)
            {
                if (AddPointToRandomSkill(diceRoller) == null)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Give the character one point in the given skill.  If that skill is already at the maximum of 6,
        /// the point goes to a random other skill instead (like <see cref="AddRandomSkillPoints"/>).
        /// </summary>
        /// <returns>The skill that received the point, or null if every skill is at the maximum</returns>
        public Skill? AddSkillPoint(Skill skill, IDiceRoller diceRoller)
        {
            if (GetSkillValue(skill) < MaximumSkillValue)
            {
                UpdateCharacterSkillValue(skill, 1);
                return skill;
            }

            return AddPointToRandomSkill(diceRoller);
        }

        private Skill? AddPointToRandomSkill(IDiceRoller diceRoller)
        {
            var availableSkills = Enum.GetValues<Skill>()
                .Where(skill => GetSkillValue(skill) < MaximumSkillValue)
                .ToArray();
            if (availableSkills.Length == 0)
            {
                return null;
            }

            var skill = availableSkills[diceRoller.RollNumber(0, availableSkills.Length - 1)];
            UpdateCharacterSkillValue(skill, 1);
            return skill;
        }

        private int GetSkillValue(Skill skill) => Skills.FirstOrDefault(x => x.Skill == skill)?.Value ?? 0;

        /// <summary>
        /// The bonus to a skill from artifacts the character holds: +1 per artifact, never taking the skill past the maximum of 6
        /// </summary>
        public int GetArtifactBonus(Skill skill)
        {
            var bonus = Artifacts.Count(x => x.BonusSkill == skill);
            return Math.Max(0, Math.Min(bonus, MaximumSkillValue - GetSkillValue(skill)));
        }

        /// <summary>
        /// The value the character rolls with: their skill plus any artifact bonus
        /// </summary>
        public int GetEffectiveSkillValue(Skill skill) => GetSkillValue(skill) + GetArtifactBonus(skill);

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