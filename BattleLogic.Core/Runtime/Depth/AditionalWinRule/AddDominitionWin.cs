using BattleLogic.Core.Battle;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Runtime.Depth.TurnEndTracker;
using BattleLogic.Core.Runtime.Rule.UniqueWin;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Depth.AditionalWinRule
{
    internal class AddDominitionWin : ITrackedWinRule
    {
        private readonly DepthLevel _requiredDepth;
        private readonly DepthLevel _startCountDepth;
        private readonly DepthLevel _markDepth;
        private readonly int _requiredMarkCount;
        public DepthLevel RequiredDepth => _requiredDepth;
        public DepthLevel StartCountDepth => _startCountDepth;
        public DepthLevel MarkDepth => _markDepth;
        public int RequiredMarkCount => _requiredMarkCount;
        public AddDominitionWin(
            DepthLevel requiredDepth,
            int requiredMarkCount,
            DepthLevel startCountDepth,
            DepthLevel markDepth)
        {
            _requiredDepth = requiredDepth;
            _requiredMarkCount = requiredMarkCount;
            _startCountDepth = startCountDepth;
            _markDepth = markDepth;
        }

        public IUniqueWin IsAddJudgeRule()
        {
            return new DominionMarkWin(_requiredMarkCount);
        }
        public ITurnEndTracker CreateTracker()
        {
            return new DepthDominionService(_startCountDepth, _markDepth);
        }
    }
}
