using OrchidCavalry.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OrchidCavalry
{
    public class CharacterPopupModel
    {
        public INavigation Navigation { get; set; }
        public Character Character { get; set; }
        public Game Game { get; set; }
    }
}
