using System;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.ActorModifier
{
    internal class DamageTargetReverseModifier : IActorEffectModifier
    {
        public ActorModifierResult Modify(
            ActorState baseActor, BattleState battleState)
        {
            var newTarget = baseActor.Definition.Name switch
            {
                BattleActor.Player =>  battleState.EnemyState,
                BattleActor.Enemy => battleState.PlayerState,
                _ => throw new NotSupportedException()
            };
            return new ActorModifierResult(
                baseActor,
                newTarget,
                true);
        }
    }
}
