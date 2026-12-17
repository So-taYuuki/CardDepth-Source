using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.CardUse.EffectApplyResult;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse.EffectProcessing.ActiveEffectProcessing
{
    internal class AddActiveEffectService : IAddActiveEffectService
    {
        public AddActiveEffectResult Apply(
            ActiveEffectDefinition activeEffectDefinition,
            EffectResolutionContext context)
        {
            var newActiveInstance = new ActiveEffectInstance(
                context.BattleActor,
                activeEffectDefinition.EffectLifetime.CreateLifetime(),
                activeEffectDefinition,
                context.BattleState.CurrentTurn);

            context.BattleState.AddActiveEffect(newActiveInstance);
            return new AddActiveEffectResult(
                newActiveInstance,
                new ActiveEffectAddedEvent(
                    context.BattleState.CurrentTurn,
                    context.BattleActor,
                    activeEffectDefinition.name));
        }
    }
}
