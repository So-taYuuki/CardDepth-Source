using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition.Damage
{
    internal class DamageActiveEffectContext : ActiveEffectContext
    {
        public HpChangeSource Source { get; }
        public BattleActor TakenActor { get; }
        public DamageActiveEffectContext(
            BattleState battleState,
            EffectTrigger effectTrigger,
            HpChangeSource damageSource,
            BattleActor takenActor)
            : base(battleState, effectTrigger)
        {
            Source = damageSource;
            TakenActor = takenActor;
        }
    }
}
