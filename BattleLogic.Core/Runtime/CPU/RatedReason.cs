using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CPU
{
    internal class RatedReason
    {
        private readonly List<string> _reasons;
        public IReadOnlyList<string> Reasons => _reasons;

        public RatedReason(IEnumerable<string> reasons)
        {
            _reasons = reasons.ToList();
        }
    }
}
