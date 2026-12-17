using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects
{
    internal enum EffectTrigger
    {
        TargetResolution,
        DamageCalculation,
        DrawCalculation,
        TurnStart,
        TurnEnd,
        DestinationResolution,
        LegalityCheck,
        DepthReference,
        MarkTake,
    }
}
