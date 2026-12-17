using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.ActorModifier
{
    internal interface IActorEffectModifier : IEffectModifier
    {
        public ActorModifierResult Modify(
            ActorState  baseActor, BattleState battleState);
    }
}
