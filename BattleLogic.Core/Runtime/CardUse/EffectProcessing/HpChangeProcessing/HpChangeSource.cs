using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing
{
    internal enum HpChangeSource
    {
        Card,
        Skill,
        DepthRule,
        Fatigue,
        FieldEffect
    }
}
