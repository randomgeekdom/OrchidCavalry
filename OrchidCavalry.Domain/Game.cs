using OrchidCavalry.Domain;
using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Quests;
using OrchidCavalry.Domain.Quests.FactionQuests;
using OrchidCavalry.Domain.Services;
using System.Runtime.Serialization;

namespace OrchidCavalry.Domain
{
    public class Game : Entity
    {
        /// <summary>
        /// Public constructor for loading JSON
        /// </summary>
        public Game()
        { }

        /// <summary>
        /// Constructor used for beginning of the game
        /// </summary>
        /// <param name="commander">Who the orchid commander is</param>
        public Game(Character commander)
        {
            Commander = commander;
            this.Characters.Add(commander);
            this.Factions.AddRange(FixedFactions.Create());
            PremadeLocations.AddTo(this);

            commander.MakeCommander();
        }

        /// <summary>
        /// The Alerts that get displayed after a turn is taken
        /// </summary>
        public List<Alert> Alerts { get; set; } = [];

        /// <summary>
        /// The members of the Orchid Cavalry
        /// </summary>
        public List<Character> Characters { get; set; } = [];

        /// <summary>
        /// The cities in the world
        /// </summary>
        public List<City> Cities { get; set; } = [];

        /// <summary>
        /// The leader of the Orchid Cavalry
        /// </summary>
        public Character? Commander { get; set; }

        public List<Guid> CompletedQuestIds { get; set; } = [];

        public List<Faction> Factions { get; set; } = [];

        /// <summary>
        /// Whether Father Samson has ever joined.  They can only join once per game
        /// </summary>
        public bool HasFatherSamsonJoined { get; set; } = false;

        /// <summary>
        /// Whether Abdulahi Sable has ever joined.  They can only join once per game
        /// </summary>
        public bool HasAbdulahiSableJoined { get; set; } = false;

        /// <summary>
        /// Whether Angel Bane has ever joined.  They can only join once per game
        /// </summary>
        public bool HasAngelBaneJoined { get; set; } = false;

        /// <summary>
        /// Whether Mark Caller has ever joined.  He can only join once per game
        /// </summary>
        public bool HasMarkCallerJoined { get; set; } = false;

        /// <summary>
        /// Artifacts characters have lost.  They are out in the world and can turn up again
        /// </summary>
        public List<Artifact> LostArtifacts { get; set; } = [];

        /// <summary>
        /// Vehicles the Cavalry holds with no pilot.  They do nothing until given to a character
        /// </summary>
        public List<Vehicle> CavalryVehicles { get; set; } = [];

        /// <summary>
        /// Vehicles lost when no members remained to inherit them.  They are out in the world and can turn up again
        /// </summary>
        public List<Vehicle> LostVehicles { get; set; } = [];

        /// <summary>
        /// The quests the cavalry has successfully completed
        /// </summary>
        public List<Guid> SuccessfulQuestIds { get; set; } = [];

        /// <summary>
        /// How many turns have been taken.  The sandbox is endless, so this is only used for scoring
        /// </summary>
        public int TurnCount { get; set; } = 0;

        /// <summary>
        /// The quests that the cavalry can undertake or are currently undertaking
        /// </summary>
        public List<Quest> Quests { get; set; } = [];

        /// <summary>
        /// Add an alert to display to the user before they take their next turn
        /// </summary>
        /// <param name="header">The header of the alert</param>
        /// <param name="message">The body of the alert</param>
        public void AddAlert(string header, string message)
        {
            Alerts.Add(new Alert(header, message));
        }

        public void AddCharacter(Character character)
        {
            this.Characters.Add(character);
        }

        public Faction AddFaction(string factionName)
        {
            var faction = new Faction(factionName, 0);
            this.Factions.Add(faction);
            return faction;
        }

        /// <summary>
        /// Add a new character to the cavalry with skill points spread randomly across their skills
        /// </summary>
        /// <param name="fullName">The character's full name</param>
        /// <param name="skillPoints">How many skill points to spread</param>
        /// <param name="diceRoller">Dice roller for picking each skill</param>
        /// <returns>The new character</returns>
        public Character AddNewCharacter(string fullName, int skillPoints, IDiceRoller diceRoller)
        {
            var splitName = fullName.Split(" ");
            var character = new Character(splitName[0], splitName.Length > 1 ? splitName[1] : "");
            character.AddRandomSkillPoints(skillPoints, diceRoller);
            this.Characters.Add(character);
            return character;
        }

        /// <summary>
        /// Found a city.  With no other factions the ruler holds all of it; otherwise the ruler holds 90% and each other faction 1%
        /// </summary>
        public City AddNewCity(string name, Guid rulingFactionId, string biome, IEnumerable<Guid>? otherFactionIds = null)
        {
            var city = new City(name, rulingFactionId, biome);
            var others = otherFactionIds?.Where(x => x != rulingFactionId).Distinct().ToList() ?? [];
            if (others.Count > 0)
            {
                city.FactionControls.Single().Control = City.FoundingRulerControl;
                city.FactionControls.AddRange(others.Select(x => new FactionControl(x, City.FoundingOtherFactionControl)));
            }

            this.Cities.Add(city);
            return city;
        }

        /// <summary>
        /// Lost locations already found.  They are never findable again
        /// </summary>
        public List<Guid> FoundLostLocationIds { get; set; } = [];

        /// <summary>
        /// Expedition artifacts already found (by the Cavalry or a sponsor).  They are never findable again
        /// </summary>
        public List<Guid> FoundExpeditionArtifactIds { get; set; } = [];

        /// <summary>
        /// What an expedition can still look for (lost locations and expedition artifacts): not yet found, and not already sought by an active expedition
        /// </summary>
        public List<IExpeditionFind> GetFindables()
        {
            var sought = this.Quests.OfType<ArchaeologicalExpeditionQuest>().Select(x => x.FindId).ToList();
            return ExpeditionFinds.CreateAll()
                .Where(x => !this.FoundLostLocationIds.Contains(x.Id) && !this.FoundExpeditionArtifactIds.Contains(x.Id) && !sought.Contains(x.Id))
                .ToList();
        }

        public void AddQuest(Quest quest)
        {
            this.Quests.Add(quest);
        }

        public void AddToFactionReputation(Faction faction, int amount)
        {
            faction.OrchidCavalryReputation += amount;
        }

        public void AddToFactionReputation(Guid factionId, int amount)
        {
            var faction = this.Factions.First(x => x.Id == factionId);
            this.AddToFactionReputation(faction, amount);
        }

        /// <summary>
        /// Lowers the Orchid Cavalry's reputation with a faction, never below 0
        /// </summary>
        /// <returns>The reputation actually lost</returns>
        public int LoseFactionReputation(Guid factionId, int amount)
        {
            var faction = this.Factions.First(x => x.Id == factionId);
            var lost = Math.Min(amount, Math.Max(faction.OrchidCavalryReputation, 0));
            faction.OrchidCavalryReputation -= lost;
            return lost;
        }

        public City GetCityByName(string name)
        {
            return this.Cities.Single(x => x.Name == name);
        }

        public Guid GetFactionByName(string bandName)
        {
            return this.Factions.First(x => x.Name == bandName).Id;
        }

        /// <summary>
        /// Get the faction with the given name, adding it if it doesn't exist yet
        /// </summary>
        /// <param name="factionName">The name of the faction</param>
        /// <returns>The faction's Id</returns>
        public Guid GetOrAddFactionByName(string factionName)
        {
            return (this.Factions.FirstOrDefault(x => x.Name == factionName) ?? this.AddFaction(factionName)).Id;
        }

        public int GetNumberOfAvailableQuestSlots()
        {
            return this.Quests.Sum(x => x.GetRequiredNumberOfCharacters());
        }

        public int GetNumberOfUndeployedCharacters()
        {
            return this.Characters.Count(x => !x.IsDeployed);
        }

        /// <summary>
        /// The number of quests the Orchid Cavalry has successfully completed
        /// </summary>
        public int GetSuccessfulQuestCount() => this.SuccessfulQuestIds.Count;

        /// <summary>
        /// The Orchid Cavalry's current reputation across all factions, including what the fixed factions started with
        /// </summary>
        public int GetTotalFactionReputation() => this.Factions.Sum(x => x.OrchidCavalryReputation);

        /// <summary>
        /// The reputation earned since the start of the game: the current total less what the fixed factions started with.
        /// Reputation lost counts against it, so it can be negative
        /// </summary>
        public int GetEarnedFactionReputation()
        {
            var startingFactions = FixedFactions.Create().Append(PsychariumOutpost.CreateBlastLegion());
            return this.GetTotalFactionReputation()
                - startingFactions.Where(x => this.Factions.Contains(x)).Sum(x => x.OrchidCavalryReputation);
        }

        /// <summary>
        /// The sandbox score: won quests, faction reputation earned since the start, and turns survived
        /// </summary>
        public int GetScore() => this.GetSuccessfulQuestCount() + this.GetEarnedFactionReputation() + this.TurnCount;

        /// <summary>
        /// Remove a dead character.  Their vehicles go to the Cavalry's inventory,
        /// or are lost out into the world if no members remain (vehicles already in the Cavalry's inventory stay)
        /// </summary>
        public void KillCharacter(Character character)
        {
            this.Characters.Remove(character);

            foreach (var vehicle in character.Vehicles.ToList())
            {
                character.Vehicles.Remove(vehicle);

                if (this.Characters.Count > 0)
                {
                    this.CavalryVehicles.Add(vehicle);
                }
                else
                {
                    this.LostVehicles.Add(vehicle);
                }
            }
        }

        /// <summary>
        /// Brings fixed vehicles and artifacts in a loaded game up to date, so saves from older versions show current descriptions
        /// </summary>
        public void RefreshFixedContent()
        {
            var currentDryadExpress = FixedVehicles.CreateDryadExpress();
            var vehicles = this.Characters.SelectMany(x => x.Vehicles).Concat(this.CavalryVehicles).Concat(this.LostVehicles);
            foreach (var vehicle in vehicles.Where(x => x.Id == FixedVehicles.DryadExpressId))
            {
                vehicle.Description = currentDryadExpress.Description;
            }

            var currentBookOfDuress = FixedArtifacts.CreateBookOfDuress();
            var artifacts = this.Characters.SelectMany(x => x.Artifacts).Concat(this.LostArtifacts);
            foreach (var artifact in artifacts.Where(x => x.Id == FixedArtifacts.BookOfDuressId))
            {
                artifact.Description = currentBookOfDuress.Description;
            }

            var currentFaerieCoat = FixedArtifacts.CreateFaerieCoat();
            foreach (var artifact in artifacts.Where(x => x.Id == FixedArtifacts.FaerieCoatId))
            {
                artifact.Description = currentFaerieCoat.Description;
            }
        }

        /// <summary>
        /// A save holds a separate copy of a character everywhere they appear.  After loading, point the commander and every quest slot
        /// back at the member in Characters, so what happens to them on a quest happens to the member
        /// </summary>
        [OnDeserialized]
        private void RestoreCharacterReferences(StreamingContext context)
        {
            this.Commander = this.FindMember(this.Commander) ?? this.Commander;

            var filledSlots = this.Quests.SelectMany(x => x.GetFilledCharacterSlots()).ToList();
            foreach (var slot in filledSlots)
            {
                slot.Character = this.FindMember(slot.Character) ?? slot.Character;
            }

            foreach (var member in this.Characters)
            {
                member.IsDeployed = filledSlots.Any(x => x.Character!.Id == member.Id);
            }
        }

        private Character? FindMember(Character? character) => this.Characters.FirstOrDefault(x => x.Id == character?.Id);

        /// <summary>
        /// Whether the character can give or take vehicles: not while they are on a quest that has started
        /// </summary>
        public bool CanCharacterMoveVehicles(Character character) => !this.Quests.Any(x => x.IsCharacterLockedIn(character));

        /// <summary>
        /// Take a vehicle from a character and keep it in the Cavalry's inventory
        /// </summary>
        /// <returns>Whether the vehicle was moved</returns>
        public bool SendVehicleToCavalry(Character pilot, Vehicle vehicle)
        {
            if (!pilot.Vehicles.Contains(vehicle) || !this.CanCharacterMoveVehicles(pilot))
            {
                return false;
            }

            pilot.Vehicles.Remove(vehicle);
            this.CavalryVehicles.Add(vehicle);
            return true;
        }

        /// <summary>
        /// Give a vehicle to a character, from the Cavalry's inventory or from another character
        /// </summary>
        /// <returns>Whether the vehicle was moved</returns>
        public bool GiveVehicle(Vehicle vehicle, Character recipient)
        {
            if (!this.CanCharacterMoveVehicles(recipient))
            {
                return false;
            }

            var pilot = this.Characters.FirstOrDefault(x => x.Vehicles.Contains(vehicle));
            if (pilot != null)
            {
                if (pilot == recipient || !this.CanCharacterMoveVehicles(pilot))
                {
                    return false;
                }

                pilot.Vehicles.Remove(vehicle);
            }
            else if (!this.CavalryVehicles.Remove(vehicle))
            {
                return false;
            }

            recipient.AddVehicle(vehicle);
            return true;
        }

        /// <summary>
        /// The character loses a random artifact, which goes back out into the world
        /// </summary>
        /// <returns>The lost artifact, or null if the character had none</returns>
        public Artifact? LoseRandomArtifact(Character character)
        {
            var artifact = character.LoseRandomArtifact();
            if (artifact != null)
            {
                this.LostArtifacts.Add(artifact);
            }

            return artifact;
        }

        public void RemoveCityByName(string cityName)
        {
            this.Cities.Remove(GetCityByName(cityName));
        }

        /// <summary>
        /// Quests in a destroyed city end, and any characters on them come home, with an alert.  With nobody on it, a quest ends silently.
        /// Archaeological expeditions are left alone: they move to a newly founded city instead
        /// </summary>
        public void EndQuestsInDestroyedCities()
        {
            var orphaned = this.Quests
                .Where(x => x is not ArchaeologicalExpeditionQuest && !this.Cities.Any(y => y.Name == x.CityName))
                .ToList();

            foreach (var quest in orphaned)
            {
                var party = quest.GetFilledCharacterSlots().Select(x => x.Character!.GetNameAndRank()).ToList();
                if (party.Count > 0)
                {
                    this.AddAlert("Quest Ended", $"{quest.CityName} has been destroyed. {string.Join(", ", party)} {(party.Count == 1 ? "has" : "have")} returned home.");
                }

                quest.UnassignAllCharacters();
                this.RemoveQuest(quest);
            }
        }

        public void RemoveQuest(Quest quest, bool wasSuccessful = false)
        {
            this.CompletedQuestIds.Add(quest.Id);
            if (wasSuccessful)
            {
                this.SuccessfulQuestIds.Add(quest.Id);
            }

            this.Quests.Remove(quest);
        }

        /// <summary>
        /// Replace the leader.  Takes the highest ranking highest skilled member
        /// </summary>
        /// <returns></returns>
        public Character? ReplaceLeader() => this.Characters.OrderByDescending(x => x.GetRankOrder()).ThenByDescending(x => x.Skills.Sum(y => y.Value.Value)).FirstOrDefault();
    }
}