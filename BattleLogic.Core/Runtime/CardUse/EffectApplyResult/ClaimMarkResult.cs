using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.Battle.ForUnity.Event;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.CardUse.EffectApplyResult
{
    internal class ClaimMarkResult : EffectResult
    {
        private BattleActor? _previousOwner;
        private DepthLevel _requestDepth;
        private BattleActor _user;
        private bool _isClaimed;

        public BattleActor? PreviousOwner => _previousOwner;
        public DepthLevel RequestDepth => _requestDepth;
        public BattleActor User => _user;
        public bool IsClaimed => _isClaimed;
        public MarkClaimedEvent MarkEvent { get; }

        public ClaimMarkResult(
            BattleActor? previousOwner,
            DepthLevel requestDepth,
            BattleActor user,
            bool isClaimed,
            MarkClaimedEvent markEvent,
            IEnumerable<EffectDefinition> followUps)
        : base(markEvent, followUps)
        {
            _previousOwner = previousOwner;
            _requestDepth = requestDepth;
            _user = user;
            _isClaimed = isClaimed;
            MarkEvent = markEvent;
        }

        public override string ToLogText()
        {
            return $"RequestDepth: {RequestDepth.Value}\n PreviousOwner: {PreviousOwner}\n" +
                $"User: {User}\n IsClaimed: {IsClaimed}\n";
        }
    }
}
