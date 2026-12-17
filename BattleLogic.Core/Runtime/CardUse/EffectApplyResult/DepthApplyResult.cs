using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;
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
    internal class DepthApplyResult : EffectResult
    {
        private DepthLevel _previousDepth;
        private DepthLevel _depthChangeRequest;
        private DepthLevel _depthChangeResult;
        
        public DepthLevel PreviousDepth => _previousDepth;
        public DepthLevel DepthChangeRequest => _depthChangeRequest;
        public DepthLevel DepthChangeResult => _depthChangeResult;
        public DepthChangedEvent DepthEvent { get; }

        public DepthApplyResult(
            DepthLevel previousDepth,
            DepthLevel depthChangeRequest,
            DepthLevel depthChangeResult,
            DepthChangedEvent depthEvent,
            IEnumerable<EffectDefinition> followUps)
        :base(depthEvent, followUps)
        {
            _previousDepth = previousDepth;
            _depthChangeRequest = depthChangeRequest;
            _depthChangeResult = depthChangeResult;
            DepthEvent = depthEvent;
        }

        public override string ToLogText()
        {
            return $"DepthChangeRequest: {DepthChangeRequest.Value}\n DepthChangeResult: {DepthChangeResult.Value}\n" +
                $"PreviousDepth: {PreviousDepth.Value}\n";
        }
    }
}
