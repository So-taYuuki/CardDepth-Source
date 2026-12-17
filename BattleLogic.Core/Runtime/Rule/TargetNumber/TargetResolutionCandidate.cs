using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule.TargetNumber
{
    internal class TargetResolutionCandidate
    {
        public TargetNumber TargetNumber { get; }
        public int Priority {  get; }
        public TargetResolutionCandidate(
            TargetNumber targetNumber, 
            int priority)
        {
            TargetNumber = targetNumber;
            Priority = priority;
        }
    }
}
