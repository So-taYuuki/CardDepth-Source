using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.Turn.LegalAction
{
    internal class DiscardInspectionResult : PreliminaryInspectionResult
    {
        public override bool IsJudge { get; }
        public int HandCount { get; }
        public int DiscardAmount { get; }
        public DiscardInspectionResult(bool isJudge, int handCount, int discardAmount)
        {
            IsJudge = isJudge;
            HandCount = handCount;
            DiscardAmount = discardAmount;
        }
    }
}
