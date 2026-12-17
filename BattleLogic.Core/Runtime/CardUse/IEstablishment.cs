using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse
{
    internal interface IEstablishment
    {
        EstablishmentResult IsEstablishment(BattleState state, CardInstance card);
    }
}
