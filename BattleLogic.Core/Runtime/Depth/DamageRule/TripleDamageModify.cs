using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.DamageRule
{
    internal class TripleDamageModify : IHpChangeModifier, IConditionalDepthRule
    {
        private readonly DepthLevel _requiredDepth;
        private readonly List<IEffectCondition> _conditions;
        public DepthLevel RequiredDepth => _requiredDepth;
        public IReadOnlyList<IEffectCondition> Conditions => _conditions;
        public TripleDamageModify(
            DepthLevel requiredDepth,
            IEnumerable<IEffectCondition> conditions)
        {
            _requiredDepth = requiredDepth;
            _conditions = conditions.ToList();
        }

        public HpChangeDetail ModifyHpChangeValue(
            HpChangeDetail hpChangeDetail,
            HpChangeCalculationContext context)
        {
            if (hpChangeDetail.Kind == HpChangeKind.Damage)
            {
                return new HpChangeDetail(hpChangeDetail.Damage.Multiply(3), hpChangeDetail.Kind);
            }
            return hpChangeDetail;
        }
    }
}
