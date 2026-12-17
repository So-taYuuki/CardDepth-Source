using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Cards.Effects.DealHp;
using System.Collections.Generic;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction
{
    internal class HealConvertReaction : IDamageReaction
    {
        public IReadOnlyList<DamageReactionResult> React(DamageReactionContext context)
        {
            var convertDamage = new DamageReactionResult(
                new HpChangeDetail(context.CurrentDamage.Damage, HpChangeKind.Heal),
                context.Owner,
                ActorType.Self,
                HpChangeProcessingKind.ModifiersOnly);
            return new List<DamageReactionResult>
            {
                convertDamage
            };
        }
    }
}
