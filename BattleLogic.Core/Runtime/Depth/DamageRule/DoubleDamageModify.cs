using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects.EffectCondition;

namespace BattleLogic.Core.Depth.DamageRule
{
    internal class DoubleDamageModify : IHpChangeModifier, IConditionalDepthRule
    {
        private readonly DepthLevel _requiredDepth;
        private readonly List<IEffectCondition> _conditions;
        public DepthLevel RequiredDepth => _requiredDepth;
        public IReadOnlyList<IEffectCondition> Conditions => _conditions;
        public DoubleDamageModify(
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
            if(hpChangeDetail.Kind == HpChangeKind.Damage)
            {
                return new HpChangeDetail(hpChangeDetail.Damage.Multiply(2), hpChangeDetail.Kind);
            }
            return hpChangeDetail;
        }
    }
}
