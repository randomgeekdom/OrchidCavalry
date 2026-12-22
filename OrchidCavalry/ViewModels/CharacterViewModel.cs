using CommunityToolkit.Mvvm.Input;
using OrchidCavalry.Domain;
using OrchidCavalry.Domain.ValueTypes;
using OrchidCavalry.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrchidCavalry.ViewModels
{
    public class CharacterViewModel : ViewModelBase
    {
        private readonly IChoicePopupService choicePopupService;
        private readonly INavigation navigation;

        public CharacterViewModel(Character character, Game game, IChoicePopupService choicePopupService, INavigation navigation)
        {
            this.Character = character;
            this.Game = game;
            this.choicePopupService = choicePopupService;
            this.navigation = navigation;

            this.SendVehicleToCavalryCommand = new RelayCommand<InventoryItemViewModel>(this.SendVehicleToCavalry, x => x?.CanMove == true);
            this.GiveVehicleCommand = new AsyncRelayCommand<InventoryItemViewModel>(this.GiveVehicleAsync, x => x?.CanMove == true);
        }

        public Character Character { get; }

        public Game Game { get; }

        /// <summary>
        /// Give one of this character's vehicles to another character
        /// </summary>
        public AsyncRelayCommand<InventoryItemViewModel> GiveVehicleCommand { get; }

        /// <summary>
        /// Take one of this character's vehicles and keep it in the Cavalry's inventory
        /// </summary>
        public RelayCommand<InventoryItemViewModel> SendVehicleToCavalryCommand { get; }
        public bool HasInventory => this.Inventory.Any();
        public bool HasSkills => this.Skills.Any();

        /// <summary>
        /// The character's artifacts and vehicles
        /// </summary>
        public IEnumerable<InventoryItemViewModel> Inventory =>
            this.Character.Artifacts.Select(x => new InventoryItemViewModel(x.Name, x.Description))
                .Concat(this.Character.Vehicles.Select(x => new InventoryItemViewModel(x.Name, x.Description, x, this.Game.CanCharacterMoveVehicles(this.Character))))
                .ToList();
        public string IsDeployed => this.Character.IsDeployed ? "Yes" : "No";
        public string Name => this.Character.GetNameAndRank();
        /// <summary>
        /// Each skill as "Knowledge: 3", with any artifact bonus after it: "Knowledge: 3 (+1)".
        /// A skill the character has no points in shows only when an artifact gives it a bonus ("Knowledge: 0 (+1)")
        /// </summary>
        public IEnumerable<string> Skills
        {
            get
            {
                var values = this.Character.Skills.ToDictionary(x => x.Skill, x => (int)x.Value);
                foreach (var skill in Enum.GetValues<Domain.Enumerations.Skill>().Where(x => !values.ContainsKey(x) && this.Character.GetArtifactBonus(x) > 0))
                {
                    values[skill] = 0;
                }

                return values
                    .OrderByDescending(x => x.Value)
                    .ThenBy(x => x.Key.ToString())
                    .Select(x =>
                    {
                        var bonus = this.Character.GetArtifactBonus(x.Key);
                        return bonus > 0 ? $"{x.Key}: {x.Value} (+{bonus})" : $"{x.Key}: {x.Value}";
                    })
                    .ToList();
            }
        }
        public IEnumerable<string> Titles => this.Character.Titles;

        private async Task GiveVehicleAsync(InventoryItemViewModel? item)
        {
            if (item?.Vehicle == null || !item.CanMove)
            {
                return;
            }

            var recipients = this.Game.Characters
                .Where(x => x.Id != this.Character.Id && this.Game.CanCharacterMoveVehicles(x))
                .ToDictionary(x => x.Id, y => y.GetNameAndRank());

            await this.choicePopupService.ShowAsync(new Choice($"Give {item.Vehicle.Name} to", recipients), id =>
            {
                this.Game.GiveVehicle(item.Vehicle, this.Game.Characters.First(x => x.Id == id));
                this.NotifyAll();
            }, this.navigation);
        }

        private void SendVehicleToCavalry(InventoryItemViewModel? item)
        {
            if (item?.Vehicle == null || !item.CanMove)
            {
                return;
            }

            this.Game.SendVehicleToCavalry(this.Character, item.Vehicle);
            this.NotifyAll();
        }
    }
}