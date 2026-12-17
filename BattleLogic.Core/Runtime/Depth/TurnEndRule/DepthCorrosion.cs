using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Depth;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.TurnEndRule
{
    internal class DepthCorrosion : ITurnEndCreateEffect
    {
        private readonly DepthLevel _requiredDepth;
        private readonly int _unitDamage;
        private List<IEffectCondition> _conditions;
        public DepthLevel RequiredDepth => _requiredDepth;
        public IReadOnlyList<IEffectCondition> Conditions => _conditions;
        public DepthCorrosion(
            DepthLevel requiredDepth,
            int unitDamage,
            IEnumerable<IEffectCondition> conditions)
        {
            _requiredDepth = requiredDepth;
            _unitDamage = unitDamage;
            _conditions = conditions.ToList();
        }

        public bool TryGetEffect(TurnEndDepthContext ctx, out EffectDefinition effect)
        {
            //差分が0以下なら腐食しない。HpChangeAmount は負を受け付けないので、
            //**効果を作る前**にここで落とす(効果に載せた条件は作った後にしか効かない)。
            if (ctx.MarkDifferenceFromOwner <= 0)
            {
                effect = null;
                return false;
            }

            effect = DealHpValueEffectDefinition.CreateToll(
                new HpChangeAmount(ctx.MarkDifferenceFromOwner * _unitDamage),
                HpChangeKind.Damage,
                ctx.Owner,
                _conditions);
            return true;
        }
    }
}
