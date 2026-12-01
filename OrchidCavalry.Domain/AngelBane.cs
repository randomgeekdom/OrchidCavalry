using OrchidCavalry.Domain.Enumerations;

namespace OrchidCavalry.Domain
{
    /// <summary>
    /// Angel Bane joins once per game when The Catharsis Outcasts' reputation is high enough.
    /// On monster quests they can roll Knowledge to prevent a death (see Quest.TryAngelBaneSave).
    /// They join carrying The Book of Duress
    /// </summary>
    public static class AngelBane
    {
        public const int RequiredReputation = 26;

        public static readonly Guid CharacterId = new("3c9e7d14-52b8-4f06-9a1e-c84b6f2d0e95");

        public static Character Create()
        {
            var character = new Character("Angel", "Bane") { Id = CharacterId };

            character.AddTitle("The Zoologist");
            character.UpdateCharacterSkillValue(Skill.Knowledge, 2);
            character.UpdateCharacterSkillValue(Skill.Destiny, 1);
            character.UpdateCharacterSkillValue(Skill.Wealth, 1);
            character.UpdateCharacterSkillValue(Skill.Willpower, 1);
            character.AddArtifact(FixedArtifacts.CreateBookOfDuress());

            return character;
        }

        public static void JoinIfReady(Game game)
        {
            var catharsisOutcasts = game.Factions.FirstOrDefault(x => x.Id == FixedFactions.CatharsisOutcastsId);
            if (catharsisOutcasts == null || catharsisOutcasts.OrchidCavalryReputation < RequiredReputation || game.HasAngelBaneJoined)
            {
                return;
            }

            game.HasAngelBaneJoined = true;
            game.AddCharacter(Create());
            game.AddAlert("New Character Joined", "Angel Bane of The Catharsis Outcasts has joined.");
        }
    }
}
