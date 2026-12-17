using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal interface IHpChangeCalculator
    {
        public HpChangeCalculationResult Calculate(
            HpChangeCalculationContext damageCalculationContext,
            HpChangeAmount damage);
    }
}
