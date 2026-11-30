using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.ValueTypes;

namespace OrchidCavalry.Domain.Quests
{
    public abstract class Quest : Entity
    {
        public Quest(string title, string description, int expiration, int requiredNumberOfCharacters, int maxNumberOfCharacters, string cityName)
        {
            this.CityName = cityName;
            this.Description = description;
            this.Expiration = expiration;

            var optionalCharacters = maxNumberOfCharacters - requiredNumberOfCharacters;

            for (int i = 0; i < requiredNumberOfCharacters; i++)
            {
                this.CharacterSlots.Add(new QuestCharacterSlot(true));
            }

            for (int i = 0; i < optionalCharacters; i++)
            {
                this.CharacterSlots.Add(new QuestCharacterSlot(false));
            }

            this.Title = title;
        }

        public List<QuestCharacterSlot> CharacterSlots { get; set; } = [];
        public string CityName { get; set; }
        public string Description { get; set; }
        public int Expiration { get; set; }
        /// <summary>
        /// Artifacts awarded to the character who wins the quest
        /// </summary>
        public List<Artifact> Artifacts { get; set; } = [];
        public string Title { get; set; }

        public abstract Task<string?> EvaluateFailStateAsync(Game game, IDiceRoller diceRoller);

        public async Task<string?> EvaluateQuestAsync(Game game, IDiceRoller diceRoller)
        {
            var city = game.GetCityByName(CityName);
            var returnText = new List<string>();
            var questSucceeded = false;
            if (Expiration > 0)
            {
                Expiration--;
                return null;
            }
            else
            {
                var monsterRampageComplete = false;

                if (this.EvaluatePreliminaryStages(game, diceRoller, returnText))
                {
                    var success = this.RollUntilSuccess(game, diceRoller, returnText, () => this.GetQuestResolutions(game).Select(x => x.Skill).ToList());

                    if (success != null)
                    {
                        monsterRampageComplete = true;
                        questSucceeded = true;

                        var (character, skill) = success.Value;
                        var resolution = this.GetQuestResolutions(game).Single(x => x.Skill == skill);
                        returnText.Add(resolution.SuccessText);
                        character.AddTitle(resolution.VictoryTitle);
                        character.AddVictory();
                        resolution.ExtraAction?.Invoke();
                        game.AddToFactionReputation(city.RulingFactionId, resolution.CityReputationModifier);

                        returnText.Add($"Special kudos to {character.GetNameAndRank()}");

                        foreach (var artifact in this.Artifacts)
                        {
                            game.LostArtifacts.Remove(artifact);
                            character.AddArtifact(artifact);
                            returnText.Add(this.GetArtifactAwardText(character, artifact));
                        }
                    }
                }

                // If not resolved, figure out what happens
                if (!monsterRampageComplete)
                {
                    var result = await this.EvaluateFailStateAsync(game, diceRoller);
                    if (result != null)
                    {
                        returnText.Add(result);
                    }
                }
            }
            game.RemoveQuest(this, questSucceeded);
            return string.Join(" ", returnText);
        }

        /// <summary>
        /// Stages that must succeed before the quest's resolutions are rolled.  Returns false if the quest failed during them.
        /// </summary>
        protected virtual bool EvaluatePreliminaryStages(Game game, IDiceRoller diceRoller, List<string> returnText) => true;

        /// <summary>
        /// The text shown when the winning character is awarded one of this quest's artifacts.  Each quest that awards artifacts must supply its own.
        /// </summary>
        protected virtual string GetArtifactAwardText(Character character, Artifact artifact) =>
            throw new InvalidOperationException($"Quest '{this.Title}' awards artifacts but does not override {nameof(GetArtifactAwardText)}.");

        /// <summary>
        /// Assigned characters roll, lowest rank first, until one succeeds or none remain.  Applies death, debilitation and enhancement.
        /// Returns the successful character and the skill they used, or null if the party was wiped out.
        /// </summary>
        protected (Character Character, Skill Skill)? RollUntilSuccess(Game game, IDiceRoller diceRoller, List<string> returnText, Func<List<Skill>> getSkills)
        {
            while (this.GetFilledCharacterSlots().Any())
            {
                foreach (var characterSlot in this.GetFilledCharacterSlots().OrderBy(x => x.Character?.GetRank()).ToArray())
                {
                    // The slot may have emptied earlier in this pass (e.g. Abdulahi Sable died attempting a revive)
                    if (characterSlot.Character == null)
                    {
                        continue;
                    }

                    var character = characterSlot.Character;

                    var skills = getSkills();

                    var highestSkill = character.Skills
                        .Where(x => skills.Contains(x.Skill))
                        .OrderByDescending(x => x.Value)
                        .FirstOrDefault();

                    if (highestSkill == null)
                    {
                        var randomSkill = skills.OrderBy(x => Guid.NewGuid()).First();
                        highestSkill = character.UpdateCharacterSkillValue(randomSkill, 0);
                    }

                    var result = diceRoller.Roll(highestSkill.Value, highestSkill.IsDebilitated, highestSkill.IsEnhanced);

                    this.ApplyRollConsequences(game, diceRoller, returnText, characterSlot, highestSkill, result);

                    if (result >= DieResult.MinorSuccess)
                    {
                        return (character, highestSkill.Skill);
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Whether Abdulahi Sable has used up his revive on this quest
        /// </summary>
        public bool HasAbdulahiSableRevived { get; set; } = false;

        /// <summary>
        /// Applies death, artifact loss, debilitation and enhancement for a character's roll
        /// </summary>
        private void ApplyRollConsequences(Game game, IDiceRoller diceRoller, List<string> returnText, QuestCharacterSlot characterSlot, CharacterSkill rolledSkill, DieResult result)
        {
            var character = characterSlot.Character!;

            var isFatal = result == DieResult.Catastrophe || result <= DieResult.Fail && character.Skills.All(x => x.IsDebilitated);

            if (isFatal && character.HasArtifacts())
            {
                // An artifact is lost instead of the character's life
                var artifact = game.LoseRandomArtifact(character)!;

                if (diceRoller.FlipCoin())
                {
                    returnText.Add($"{character.GetNameAndRank()} lost the {artifact.Name} but survived, and has withdrawn from the quest.");
                    characterSlot.UnassignCharacter();
                }
                else
                {
                    returnText.Add($"{character.GetNameAndRank()} lost the {artifact.Name} but survived, and fights on.");
                }
            }
            else if (isFatal)
            {
                returnText.Add($"{character.GetNameAndRank()} has been killed in action.");

                if (!this.TryAbdulahiSableRevive(game, diceRoller, returnText, character))
                {
                    game.KillCharacter(character);
                    characterSlot.UnassignCharacter();
                }
            }
            else
            {
                if (result == DieResult.Fail)
                {
                    character.UpdateCharacterSkillValue(rolledSkill.Skill, 1);
                    character.DebilitateRandomCharacterSkill();
                }

                if (result <= DieResult.MinorSuccess)
                {
                    character.DebilitateRandomCharacterSkill();
                }

                if (result == DieResult.PerfectSuccess)
                {
                    character.EnhanceRandomCharacterSkill();
                }
            }
        }

        /// <summary>
        /// If Abdulahi Sable is on this quest and has not used up his revive, he rolls Aura to revive a fallen companion (never himself).
        /// Minor Success or better revives them, who fight on as they were, and uses up the revive; a Catastrophe uses up the revive; a Fail does not.
        /// His roll has the same consequences for him as a quest roll.
        /// </summary>
        /// <returns>Whether the fallen companion was revived</returns>
        private bool TryAbdulahiSableRevive(Game game, IDiceRoller diceRoller, List<string> returnText, Character fallen)
        {
            if (this.HasAbdulahiSableRevived || fallen.Id == AbdulahiSable.CharacterId)
            {
                return false;
            }

            var abdulahiSlot = this.GetFilledCharacterSlots().FirstOrDefault(x => x.Character!.Id == AbdulahiSable.CharacterId);
            if (abdulahiSlot == null)
            {
                return false;
            }

            var abdulahi = abdulahiSlot.Character!;
            var aura = abdulahi.UpdateCharacterSkillValue(Skill.Aura, 0);

            var result = diceRoller.Roll(aura.Value, aura.IsDebilitated, aura.IsEnhanced);

            if (result >= DieResult.MinorSuccess || result == DieResult.Catastrophe)
            {
                this.HasAbdulahiSableRevived = true;
            }

            if (result >= DieResult.MinorSuccess)
            {
                returnText.Add($"{abdulahi.GetNameAndRank()} revived {fallen.GetNameAndRank()}, who fights on.");
            }
            else
            {
                returnText.Add($"{abdulahi.GetNameAndRank()} failed to revive {fallen.GetNameAndRank()}.");
            }

            this.ApplyRollConsequences(game, diceRoller, returnText, abdulahiSlot, aura, result);

            return result >= DieResult.MinorSuccess;
        }

        /// <summary>
        /// Whether a city's fail-state roll costs the ruling faction 1 reputation: a Catastrophe always does, a Fail does on a coin flip
        /// </summary>
        protected static bool IsFailStateReputationLost(DieResult result, IDiceRoller diceRoller) =>
            result == DieResult.Catastrophe || result == DieResult.Fail && diceRoller.FlipCoin();

        /// <summary>
        /// Lowers the Orchid Cavalry's reputation with a faction (never below 0) and adds the alert text when anything was lost
        /// </summary>
        protected static void LoseFailStateReputation(Game game, Guid factionId, int amount, List<string> returnText)
        {
            var lost = game.LoseFactionReputation(factionId, amount);
            if (lost > 0)
            {
                var faction = game.Factions.First(x => x.Id == factionId);
                returnText.Add($"The Orchid Cavalry's reputation with {faction.Name} fell by {lost}.");
            }
        }

        public IEnumerable<QuestCharacterSlot> GetFilledCharacterSlots() => CharacterSlots.Where(x => x.Character != null);

        public int GetMaxNumberOfCharacters() => this.CharacterSlots.Count;

        public abstract List<QuestResolution> GetQuestResolutions(Game game);

        public int GetRequiredNumberOfCharacters() => this.CharacterSlots.Where(x => x.IsMandatory).Count();

        public override string ToString()
        {
            return this.Title;
        }
    }
}