using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Rule.TargetNumber
{
    internal sealed class TargetNumber
    {
        private int _target;
        public int Target => _target;

        public TargetNumber(int target)
        {
            _target = target;
        }
        public TargetNumber ChangeNumber(int newTarget)
        {
            return new TargetNumber(newTarget);
        }

        public TargetNumber AddNumber(int addValue)
        {
            return new TargetNumber(_target + addValue);
        }
    }
}
