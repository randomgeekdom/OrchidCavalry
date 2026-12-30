using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.ValueTypes;

namespace OrchidCavalry.Domain.Quests
{
    public abstract class Quest : Entity
    {
        /// <param name="expiration">Time to start: turns of prep before the quest starts</param>
        /// <param name="resolutionTime">Time to resolution: turns from the quest starting to it resolving</param>
        public Quest(string title, string description, int expiration, int resolutionTime, int requiredNumberOfCharacters, int maxNumberOfCharacters, string cityName)
        {
            this.CityName = cityName;
            this.Description = description;
            this.Expiration = expiration;
            this.ResolutionTime = resolutionTime;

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
        /// <summary>
        /// Time to start: the turns of prep left before the quest starts.  During prep characters can be swapped in and out
        /// </summary>
        public int Expiration { get; set; }

        /// <summary>
        /// Time to resolution: once the quest has started, the turns left before it resolves
        /// </summary>
        public int ResolutionTime { get; set; }

        /// <summary>
        /// Whether prep is over and the quest is under way.  Its characters are locked in: they can't be swapped, and can't give or take vehicles
        /// </summary>
        public bool HasStarted { get; set; } = false;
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

            if (!this.HasStarted)
            {
                this.Expiration = Math.Max(this.Expiration - 1, 0);
                if (this.Expiration > 0)
                {
                    return null;
                }

                if (this.NeedsMandatoryCharacters())
                {
                    // Not enough characters: the quest doesn't happen, and its fail state runs as usual
                    var failText = await this.EvaluateFailStateAsync(game, diceRoller);
                    this.UnassignAllCharacters();
                    game.RemoveQuest(this);
                    return failText;
                }

                this.Start();
                return null;
            }

            this.ResolutionTime = Math.Max(this.ResolutionTime - 1, 0);
            if (this.ResolutionTime > 0)
            {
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
                        var winnerText = resolution.WinnerAction?.Invoke(character, diceRoller);
                        if (winnerText != null)
                        {
                            returnText.Add(winnerText);
                        }
                        character.AddTitle(resolution.VictoryTitle);
                        character.AddVictory();
                        resolution.ExtraAction?.Invoke(diceRoller);
                        if (resolution.CityReputationModifier != 0)
                        {
                            // With co-rulers, one of them is picked at random
                            game.AddToFactionReputation(city.GetRandomRulerId(diceRoller), resolution.CityReputationModifier);
                        }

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

            // The quest is over: the survivors are free for other quests
            this.UnassignAllCharacters();
            game.RemoveQuest(this, questSucceeded);
            return string.Join(" ", returnText);
        }

        private readonly List<DieResult> questRolls = [];

        /// <summary>
        /// The party's quest rolls made while the quest resolved
        /// </summary>
        protected IReadOnlyList<DieResult> QuestRolls => this.questRolls;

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
                foreach (var characterSlot in this.GetFilledCharacterSlots().OrderBy(x => x.Character!.GetRankOrder()).ToArray())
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
                        .OrderByDescending(x => character.GetEffectiveSkillValue(x.Skill))
                        .FirstOrDefault();

                    // A skill the character has no points in can still be their best through an artifact bonus
                    var bonusOnlySkill = skills
                        .Where(s => character.Skills.All(x => x.Skill != s) && character.GetArtifactBonus(s) > 0)
                        .Cast<Skill?>()
                        .FirstOrDefault();
                    if (bonusOnlySkill != null && (highestSkill == null || character.GetEffectiveSkillValue(bonusOnlySkill.Value) > character.GetEffectiveSkillValue(highestSkill.Skill)))
                    {
                        highestSkill = character.UpdateCharacterSkillValue(bonusOnlySkill.Value, 0);
                    }

                    if (highestSkill == null)
                    {
                        var randomSkill = skills.OrderBy(x => Guid.NewGuid()).First();
                        highestSkill = character.UpdateCharacterSkillValue(randomSkill, 0);
                    }

                    var result = diceRoller.Roll(character.GetEffectiveSkillValue(highestSkill.Skill), highestSkill.IsDebilitated, highestSkill.IsEnhanced);
                    this.questRolls.Add(result);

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

            if (isFatal && this.TryAngelBaneSave(game, diceRoller, returnText, characterSlot))
            {
                return;
            }

            if (isFatal && character.HasArtifacts())
            {
                // An artifact is lost instead of the character's life
                var artifact = game.LoseRandomArtifact(character)!;

                if (diceRoller.FlipCoin())
                {
                    returnText.Add($"{character.GetNameAndRank()} lost {artifact.Name} but survived, and has withdrawn from the quest.");
                    characterSlot.UnassignCharacter();
                }
                else
                {
                    returnText.Add($"{character.GetNameAndRank()} lost {artifact.Name} but survived, and fights on.");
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
        /// Whether a character who dies on this quest dies at the hands of a creature (for Angel Bane's save)
        /// </summary>
        protected virtual bool AreDeathsByCreatures => false;

        /// <summary>
        /// Whether Angel Bane has used up their save on this quest
        /// </summary>
        public bool HasAngelBaneSaved { get; set; } = false;

        /// <summary>
        /// True while Angel Bane's save roll is being resolved, so the consequences of that roll cannot trigger another save
        /// </summary>
        private bool isAngelBaneSaving = false;

        /// <summary>
        /// If this is a quest against a creature and Angel Bane is on it and has not used up their save, they roll Knowledge to prevent a death (their own included).
        /// Minor Success or better saves the character, who withdraws from the quest, and uses up the save; a Catastrophe uses up the save; a Fail does not.
        /// Their roll has the same consequences for them as a quest roll.  This happens before an artifact is lost or Abdulahi Sable revives.
        /// </summary>
        /// <returns>Whether the death has been fully dealt with: the character was saved, or Angel Bane was saving themself and their own roll was fatal (already applied)</returns>
        private bool TryAngelBaneSave(Game game, IDiceRoller diceRoller, List<string> returnText, QuestCharacterSlot fallenSlot)
        {
            if (!this.AreDeathsByCreatures || this.HasAngelBaneSaved || this.isAngelBaneSaving)
            {
                return false;
            }

            var angelSlot = this.GetFilledCharacterSlots().FirstOrDefault(x => x.Character!.Id == AngelBane.CharacterId);
            if (angelSlot == null)
            {
                return false;
            }

            var angel = angelSlot.Character!;
            var fallen = fallenSlot.Character!;
            var isSelf = angelSlot == fallenSlot;
            var knowledge = angel.UpdateCharacterSkillValue(Skill.Knowledge, 0);

            var result = diceRoller.Roll(angel.GetEffectiveSkillValue(Skill.Knowledge), knowledge.IsDebilitated, knowledge.IsEnhanced);

            if (result >= DieResult.MinorSuccess || result == DieResult.Catastrophe)
            {
                this.HasAngelBaneSaved = true;
            }

            if (result >= DieResult.MinorSuccess)
            {
                returnText.Add(isSelf
                    ? $"{angel.GetNameAndRank()} saved themself and has withdrawn from the quest."
                    : $"{angel.GetNameAndRank()} saved {fallen.GetNameAndRank()}, who has withdrawn from the quest.");
            }
            else
            {
                returnText.Add(isSelf
                    ? $"{angel.GetNameAndRank()} failed to save themself."
                    : $"{angel.GetNameAndRank()} failed to save {fallen.GetNameAndRank()}.");
            }

            this.isAngelBaneSaving = true;
            try
            {
                this.ApplyRollConsequences(game, diceRoller, returnText, angelSlot, knowledge, result);
            }
            finally
            {
                this.isAngelBaneSaving = false;
            }

            if (result >= DieResult.MinorSuccess)
            {
                fallenSlot.UnassignCharacter();
                return true;
            }

            // Angel Bane's failed attempt to save themself was itself fatal, and its consequences have already been applied
            var ownRollWasFatal = result == DieResult.Catastrophe || result <= DieResult.Fail && angel.Skills.All(x => x.IsDebilitated);
            return isSelf && ownRollWasFatal;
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

            var result = diceRoller.Roll(abdulahi.GetEffectiveSkillValue(Skill.Aura), aura.IsDebilitated, aura.IsEnhanced);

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

        /// <summary>
        /// Assign a character to one of this quest's slots.  Only allowed during prep, before the quest has started
        /// </summary>
        /// <returns>Whether the character was assigned</returns>
        public bool AssignCharacter(QuestCharacterSlot characterSlot, Character character)
        {
            if (this.HasStarted)
            {
                return false;
            }

            characterSlot.AssignCharacter(character);
            return true;
        }

        /// <summary>
        /// Prep is over: the quest starts and its characters are locked in.
        /// If The Dryad Express's pilot is on the quest, its time to resolution drops by 1 (never below 0)
        /// </summary>
        public void Start()
        {
            this.HasStarted = true;

            if (this.GetFilledCharacterSlots().Any(x => x.Character!.Vehicles.Any(y => y.Id == FixedVehicles.DryadExpressId)))
            {
                this.ResolutionTime = Math.Max(this.ResolutionTime - 1, 0);
            }
        }

        /// <summary>
        /// Whether the character is on this quest after it has started (locked in)
        /// </summary>
        public bool IsCharacterLockedIn(Character character) =>
            this.HasStarted && this.GetFilledCharacterSlots().Any(x => x.Character!.Id == character.Id);

        public void UnassignAllCharacters()
        {
            foreach (var slot in this.CharacterSlots)
            {
                slot.UnassignCharacter();
            }
        }

        public IEnumerable<QuestCharacterSlot> GetFilledCharacterSlots() => CharacterSlots.Where(x => x.Character != null);

        public int GetMaxNumberOfCharacters() => this.CharacterSlots.Count;

        public abstract List<QuestResolution> GetQuestResolutions(Game game);

        /// <summary>
        /// Whether the quest is still in prep without enough characters to go ahead
        /// </summary>
        public bool NeedsMandatoryCharacters() => !this.HasStarted && this.GetFilledCharacterSlots().Count() < this.GetRequiredNumberOfCharacters();

        public int GetRequiredNumberOfCharacters() => this.CharacterSlots.Where(x => x.IsMandatory).Count();

        public override string ToString()
        {
            return this.Title;
        }
    }
}