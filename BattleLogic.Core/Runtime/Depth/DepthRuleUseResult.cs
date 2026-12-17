using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.Battle.ForUnity.Event;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth
{
    internal class DepthRuleUseResult
    {
        private List<EffectResult> _effectResults;
        private List<BattleEvent> _event;
        public IReadOnlyList<EffectResult> EffectResults => _effectResults;
        public IReadOnlyList<BattleEvent> Event => _event;

        public DepthRuleUseResult(
            IEnumerable<EffectResult> effectResults,
            IEnumerable<BattleEvent> depthEvent)
        {
            _effectResults = effectResults.ToList();
            _event = depthEvent.ToList();
        }

    }
}
