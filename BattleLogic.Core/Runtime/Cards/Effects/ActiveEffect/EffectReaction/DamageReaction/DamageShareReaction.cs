using System.Collections.Generic;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.Runtime.Cards.Effects.DealHp;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction
{
    internal class DamageShareReaction : IDamageReaction
    {
        private readonly HpChangeAmount _tax;
        public HpChangeAmount Tax => _tax;
        public DamageShareReaction(HpChangeAmount tax)
        {
            _tax = tax;
        }
        
        public IReadOnlyList<DamageReactionResult> React(DamageReactionContext context)
        {
            var taxDamage = new DamageReactionResult(
                new HpChangeDetail(_tax, HpChangeKind.Damage),
                context.Owner,
                ActorType.Self,
                HpChangeProcessingKind.Raw);
            var reflectionDamage = new DamageReactionResult(
                new HpChangeDetail(context.BaseDamage.Damage, HpChangeKind.Damage),
                context.Owner,
                ActorType.Opponent,
                HpChangeProcessingKind.ModifiersOnly);

            return new List<DamageReactionResult>
            {
                taxDamage,
                reflectionDamage
            };
        }
    }
}
