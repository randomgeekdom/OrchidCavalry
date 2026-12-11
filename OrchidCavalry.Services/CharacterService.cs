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