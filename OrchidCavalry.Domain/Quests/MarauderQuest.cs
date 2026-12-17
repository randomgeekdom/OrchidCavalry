using OrchidCavalry.Domain.Enumerations;
using OrchidCavalry.Domain.Services;
using OrchidCavalry.Domain;

namespace OrchidCavalry.Domain.Quests
{
    /// <summary>
    /// A quest of 1 to 3 characters to stop a band of marauders from terrorizing a city
    /// </summary>
    public class MarauderQuest(string title, string description, string bandName, string bandLeaderName, string cityName) : Quest(title, description, 5, 2, 1, 3, cityName)
    {
        public string BandLeaderName { get; set; } = bandLeaderName;
        public string BandName { get; set; } = bandName;

        public const int TakeoverMinimumControl = 51;
        public const int TakeoverMaximumControl = 70;

        /// <summary>
        /// Create a marauder quest
        /// </summary>
        /// <param name="bandName">The name of the marauder band</param>
        /// <param name="bandLeaderName">The name of the band's leader</param>
        /// <param name="cityName">The city where it's happening</param>
        /// <returns></returns>
        public static MarauderQuest Create(string bandName, string bandLeaderName, string cityName)
        {
            return new MarauderQuest($"Marauders!!!", $"A band of marauders has been seen heading toward the city of {cityName}", bandName, bandLeaderName, cityName);
        }

        public override async Task<string?> EvaluateFailStateAsync(Game game, IDiceRoller diceRoller)
        {
            return await Task.Run(() =>
            {
                var city = game.GetCityByName(this.CityName);
                var currentPopulation = city.Population;
                var newPopulation = currentPopulation;

                // With co-rulers, one of them is picked at random to lose the reputation
                var rulingFactionId = city.GetRandomRulerId(diceRoller);
                var reputationLost = 0;

                var maraudingComplete = false;
                var returnText = new List<string>();

                while (newPopulation > 0 && !maraudingComplete)
                {
                    var result = diceRoller.Roll(0, isDebilitated: true);

                    if (IsFailStateReputationLost(result, diceRoller))
                    {
                        reputationLost++;
                    }

                    if (result < DieResult.Success)
                    {
                        newPopulation--;
                    }

                    // Marauders can never take over the outpost; there a Catastrophe is treated like a Fail
                    if (result == DieResult.Catastrophe && !PsychariumOutpost.IsOutpost(city))
                    {
                        returnText.Add($"The band of marauders known as {BandName} have taken control of the city of {CityName}.");
                        // Killing all who stand in their way, the band takes 51-70% control, a point at a time from random factions
                        var bandId = game.GetOrAddFactionByName(BandName);
                        var share = diceRoller.RollNumber(TakeoverMinimumControl, TakeoverMaximumControl);
                        city.GainControl(bandId, Math.Max(share - city.GetControl(bandId), 0), diceRoller);
                        break;
                    }

                    if (result >= DieResult.MinorSuccess)
                    {
                        returnText.Add($"The band of marauders known as {BandName} has been been thwarted by the local population of {CityName}.");
                        maraudingComplete = true;
                    }
                }

                if (PsychariumOutpost.IsOutpost(city))
                {
                    PsychariumOutpost.ApplyFailStatePopulation(city, newPopulation, BandName, diceRoller, returnText);
                }
                else if (newPopulation < 10)
                {
                    game.RemoveCityByName(this.CityName);
                    returnText.Add($"The {BandName}'s rampage killed most of the people of {CityName}.  Whoever was left escaped and the city is no more.");
                }
                else
                {
                    city.Population = newPopulation;
                }

                LoseFailStateReputation(game, rulingFactionId, reputationLost, returnText);

                return string.Join(" ", returnText);
            });
        }

        public override List<QuestResolution> GetQuestResolutions(Game game)
        {
            return
            [
                new QuestResolution(Skill.Melee, $"The group of marauders called {BandName} was routed from the city of {CityName} thanks to the Orchid Cavalry.", $"Defender of {CityName}"),
                new QuestResolution(Skill.Target, $"The group of marauders called {BandName} was routed from the city of {CityName} thanks to the Orchid Cavalry.", $"Defender of {CityName}"),
                new QuestResolution(Skill.Influence, $"The group of marauders called {BandName} was thwarted.  Their leader, {BandLeaderName} has agreed to join the Orchid Cavalry.", $"Defender of {CityName}", extraAction: diceRoller => game.AddNewCharacter(this.BandLeaderName, diceRoller.RollNumber(1, 10) + 10, diceRoller))
            ];
        }
    }
}