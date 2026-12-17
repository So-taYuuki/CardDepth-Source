using BattleLogic.Core.Actor;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectModifier.ActorModifier
{
    internal class ActorModifierResult
    {
        public ActorState BeforeActorState { get; }
        public ActorState AfterActorState { get; }
        public bool ShouldConsumeSource { get; }

        public ActorModifierResult(
            ActorState beforeActorState,
            ActorState afterActorState,
            bool shouldConsumeSource)
        {
            BeforeActorState = beforeActorState;
            AfterActorState = afterActorState;
            ShouldConsumeSource = shouldConsumeSource;
        }
    }
}