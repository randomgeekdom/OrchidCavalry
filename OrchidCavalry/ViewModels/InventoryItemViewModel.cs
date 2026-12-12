using OrchidCavalry.Domain;

namespace OrchidCavalry.ViewModels
{
    /// <summary>
    /// An artifact or vehicle shown in a character's Inventory, or a vehicle in the Cavalry's inventory
    /// </summary>
    /// <param name="Vehicle">The vehicle, or null for an artifact</param>
    /// <param name="CanMove">Whether the vehicle can be moved right now</param>
    public record InventoryItemViewModel(string Name, string Description, Vehicle? Vehicle = null, bool CanMove = false)
    {
        public bool IsVehicle => this.Vehicle != null;
    }
}
