using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Services;
using Rollbard.Library.Rollers.Interfaces;

namespace OrchidCavalry.Services
{
    public class CharacterService(INameRoller nameRoller, IDiceRoller diceRoller) : ICharacterService
    {
        private readonly IDiceRoller diceRoller = diceRoller;
        private readonly INameRoller nameRoller = nameRoller;

        /// <summary>
        /// The skill points a new game's Commander starts with
        /// </summary>
        public const int StartingCommanderSkillPoints = 12;

        /// <summary>
        /// Create the Commander a new game starts with, their skill points spread randomly across their skills
        /// </summary>
        public Character CreateStartingCommander(string firstName)
        {
            var character = new Character(firstName, "Orchid");
            character.AddRandomSkillPoints(StartingCommanderSkillPoints, this.diceRoller);
            return character;
        }

        /// <summary>
        /// Generate a conscript: a random name and a d6 of skill points spread randomly across their skills
        /// </summary>
        /// <returns>The new character</returns>
        public Character GenerateCharacter()
        {
            var character = new Character(this.nameRoller.GetFirstName(), this.nameRoller.GetLastName());
            character.AddRandomSkillPoints(this.diceRoller.RollNumber(1, 6), this.diceRoller);
            return character;
        }
    }
}