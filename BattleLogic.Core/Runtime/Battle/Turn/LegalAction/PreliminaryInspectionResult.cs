using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.Turn.LegalAction
{
    internal abstract class PreliminaryInspectionResult
    {
        public virtual bool IsJudge { get; }
    }
}
