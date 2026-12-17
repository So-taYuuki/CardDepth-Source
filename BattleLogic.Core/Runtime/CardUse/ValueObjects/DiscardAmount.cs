using BattleLogic.Core.Battle;
using BattleLogic.Core.Runtime.Cards.Effects.CardMoveEffect;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.CardUse.ValueObjects
{
    internal class DiscardAmount
    {
        private int _discardValue;
        public int DiscardValue => _discardValue;

        public DiscardAmount(int discardValue)
        {
            if (discardValue < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(discardValue));
            }
            _discardValue = discardValue;
        }
    }
}
