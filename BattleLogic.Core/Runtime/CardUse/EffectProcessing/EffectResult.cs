using BattleLogic.Core.Battle.ForUnity.Event;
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
namespace BattleLogic.Core.CardUse.EffectProcessing
{
    internal abstract class EffectResult
    {
        public BattleEvent Event;
        public abstract string ToLogText();
        public IReadOnlyList<EffectDefinition> FollowUps { get; }

        protected EffectResult(
            BattleEvent battleEvent,
            IEnumerable<EffectDefinition> followUps)
        {
            Event = battleEvent;
            FollowUps = followUps.ToList();
        }
    }
}
