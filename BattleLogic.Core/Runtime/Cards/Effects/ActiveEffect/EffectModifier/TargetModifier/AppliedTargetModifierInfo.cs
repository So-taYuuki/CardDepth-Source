using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.TargetModifier
{
    internal class AppliedTargetModifierInfo
    {
        public string SourceName { get; }
        public string ModifierName { get; }
        public TargetNumber BeforeTargetNumber { get; }
        public TargetNumber AfterTargetNumber { get; }
        public AppliedTargetModifierInfo(
            string sourceName, string modifierName, TargetNumber beforeTargetNumber, TargetNumber afterTargetNumber)
        {
            SourceName = sourceName;
            ModifierName = modifierName;
            BeforeTargetNumber = beforeTargetNumber;
            AfterTargetNumber = afterTargetNumber;
        }
    }
}
