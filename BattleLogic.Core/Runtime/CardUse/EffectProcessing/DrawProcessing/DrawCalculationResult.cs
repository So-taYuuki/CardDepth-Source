using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing
{
    internal class DrawCalculationResult
    {
        public Draw BaseDrawCount { get; }
        public Draw FinalDrawCount { get; }
        public DrawCalculationResult(Draw baseDrawCount, Draw finalDrawCount)
        {
            BaseDrawCount = baseDrawCount;
            FinalDrawCount = finalDrawCount;
        }
    }
}
