using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Runtime.Cards.Effects.DealHp;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectReaction.DamageReaction
{
    internal class DamageReactionResult
    {
        public HpChangeDetail Damage { get; }
        public BattleActor Owner { get; }
        public ActorType Target { get; }
        public HpChangeProcessingKind Processing { get; }

        public DamageReactionResult(
            HpChangeDetail damage,
            BattleActor owner,
            ActorType target,
            HpChangeProcessingKind processing)
        {
            Damage = damage;
            Owner = owner;
            Target = target;
            Processing = processing;
        }
    }
}
