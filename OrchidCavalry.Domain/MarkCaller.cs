using OrchidCavalry.Domain.Enumerations;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Mark Caller joins once per game when The Memoranda's reputation is high enough.
    /// He joins piloting The Dryad Express
    /// </summary>
    public static class MarkCaller
    {
        public const int RequiredReputation = 20;

        public static readonly Guid CharacterId = new("d58e2b17-3a9c-4f60-8e41-b7c05f2a6d93");

        public static Character Create()
        {
            var character = new Character("Mark", "Caller") { Id = CharacterId };

            character.AddTitle("The Airshipmen");
            character.UpdateCharacterSkillValue(Skill.Tinker, 3);
            character.UpdateCharacterSkillValue(Skill.Willpower, 2);
            character.UpdateCharacterSkillValue(Skill.Wealth, 2);
            character.UpdateCharacterSkillValue(Skill.Assist, 1);
            character.UpdateCharacterSkillValue(Skill.Target, 1);
            character.UpdateCharacterSkillValue(Skill.Resilience, 1);
            character.AddVehicle(FixedVehicles.CreateDryadExpress());

            return character;
        }

        public static void JoinIfReady(Game game)
        {
            var memoranda = game.Factions.FirstOrDefault(x => x.Id == FixedFactions.MemorandaId);
            if (memoranda == null || memoranda.OrchidCavalryReputation < RequiredReputation || game.HasMarkCallerJoined)
            {
                return;
            }

            game.HasMarkCallerJoined = true;
            game.AddCharacter(Create());
            game.AddAlert("New Character Joined", "Mark Caller The Airshipmen of The Memoranda has joined.");
        }
    }
}
