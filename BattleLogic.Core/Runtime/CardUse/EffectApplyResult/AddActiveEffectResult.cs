using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BattleLogic.Core.Cards.Effects;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
namespace BattleLogic.Core.CardUse.EffectApplyResult
{
    internal class AddActiveEffectResult : EffectResult
    {
        public ActiveEffectInstance Instance { get; }
        public ActiveEffectAddedEvent AddEvent { get; }
        public AddActiveEffectResult(
            ActiveEffectInstance instance, 
            ActiveEffectAddedEvent addEvent)
        :base(addEvent, new List<EffectDefinition>{ })
        {
            Instance = instance;
            AddEvent = addEvent;
        }

        public override string ToLogText()
        {
            return $"AddActiveEffect: {Instance.ActiveEffectDefinition.name}";
        }
    }
}
