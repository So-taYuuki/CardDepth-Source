using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Cards.Effects.ActiveEffect;

namespace BattleLogic.Core.Actor
{
    internal class ActorModifyResult
    {
        public ActorState BeforeActor { get; }
        public ActorState AfterActor { get; }
        public IReadOnlyList<ActiveEffectInstance> ActiveEffects { get; }
        public bool WasChanged { get; }

        public ActorModifyResult(
            ActorState beforeActor,
            ActorState actorState,
            IEnumerable<ActiveEffectInstance> activeEffects,
            bool wasChanged)
        {
            BeforeActor = beforeActor;
            AfterActor = actorState;
            ActiveEffects = activeEffects.ToList();
            WasChanged = wasChanged;
        }
    }
}
