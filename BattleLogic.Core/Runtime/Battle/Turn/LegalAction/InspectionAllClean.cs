using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.Turn.LegalAction
{
    internal class InspectionAllClean : PreliminaryInspectionResult
    {
        public override bool IsJudge { get; }
        public InspectionAllClean(bool isJudge) { IsJudge = isJudge; }
    }
}
