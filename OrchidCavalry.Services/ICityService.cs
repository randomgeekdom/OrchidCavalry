using OrchidCavalry.Domain;

namespace OrchidCavalry.Services
{
    public interface ICityService
    {
        Task<City> GetUnthreatenedRandomCityAsync(Game game);

        /// <summary>
        /// Found the random cities a new game starts with, on top of any premade ones
        /// </summary>
        Task SeedStartingCitiesAsync(Game game);
        Task IncreasePopulationAsync(IEnumerable<City> cities);

        /// <summary>
        /// Founds a new city in place of any destroyed city that still has an archaeological expedition, ruled by the expedition's sponsor.  The expedition carries on near it
        /// </summary>
        Task ReplaceDestroyedExpeditionCitiesAsync(Game game);
    }
}