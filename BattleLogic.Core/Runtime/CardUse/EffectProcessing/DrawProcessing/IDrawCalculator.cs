using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing
{
    internal interface IDrawCalculator
    {
        public DrawCalculationResult Calculate(DrawCalculationContext drawCalculationContext);
    }
}
