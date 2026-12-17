using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.EffectProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect
{
    internal class ActiveEffectUseResult
    {
        public IReadOnlyList<EffectResult> EffectResults { get; }
        public IReadOnlyList<ActiveEffectAppliedEvent> EffectAppliedEvent { get; }

        public ActiveEffectUseResult(
            IEnumerable<EffectResult> effectResults,
            IEnumerable<ActiveEffectAppliedEvent> effectAppliedEvent)
        {
            EffectResults = effectResults.ToList();
            EffectAppliedEvent = effectAppliedEvent.ToList();
        }
    }
}
