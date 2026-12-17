using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.TargetModifier
{
    internal interface ITargetEffectModifier : IEffectModifier
    {
        public TargetModifierResult Modify(TargetNumber baseTarget);
    }
}
