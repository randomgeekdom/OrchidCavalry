using OrchidCavalry.Domain;

namespace OrchidCavalry.Services
{
    public interface ICharacterService
    {
        Character GenerateCharacter();

        Character CreateStartingCommander(string firstName);
    }
}