using System;
using System.Collections.Generic;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.Runtime.Cards.Effects.DealHp;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction
{
    internal class DamageReflectReaction : IDamageReaction
    {
        private readonly int _max;
        public int Max => _max;

        public DamageReflectReaction(int max)
        {
            _max = max;
        }
        public IReadOnlyList<DamageReactionResult> React(DamageReactionContext context)
        {
            var reflectionDamage = new DamageReactionResult(
                new HpChangeDetail(
                    new HpChangeAmount(Math.Min(context.CurrentDamage.Damage.Value, _max)),
                    HpChangeKind.Damage),
                context.Owner,
                ActorType.Opponent,
                HpChangeProcessingKind.ModifiersOnly);
            return new List<DamageReactionResult> { reflectionDamage };
        }
    }
}
