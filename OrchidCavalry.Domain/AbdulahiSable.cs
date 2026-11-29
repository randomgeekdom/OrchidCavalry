using OrchidCavalry.Domain.Enumerations;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Abdulahi Sable joins once per game when The Necromantic League's reputation is high enough.
    /// Once per quest he can revive a fallen companion with an Aura roll (see Quest.TryAbdulahiSableRevive)
    /// </summary>
    public static class AbdulahiSable
    {
        public const int RequiredReputation = 28;

        public static readonly Guid CharacterId = new("e47c2a9b-1d6f-4e83-b05a-6f9d2c8e1a37");

        public static Character Create()
        {
            var character = new Character("Abdulahi", "Sable") { Id = CharacterId };

            character.AddTitle("The Reanimator");
            character.UpdateCharacterSkillValue(Skill.Aura, 1);
            character.UpdateCharacterSkillValue(Skill.Influence, 1);
            character.UpdateCharacterSkillValue(Skill.Resilience, 1);

            return character;
        }

        public static void JoinIfReady(Game game)
        {
            var necromanticLeague = game.Factions.FirstOrDefault(x => x.Id == FixedFactions.NecromanticLeagueId);
            if (necromanticLeague == null || necromanticLeague.OrchidCavalryReputation < RequiredReputation || game.HasAbdulahiSableJoined)
            {
                return;
            }

            game.HasAbdulahiSableJoined = true;
            game.AddCharacter(Create());
            game.AddAlert("New Character Joined", "Abdulahi Sable of the Necromantic League has joined.");
        }
    }
}
