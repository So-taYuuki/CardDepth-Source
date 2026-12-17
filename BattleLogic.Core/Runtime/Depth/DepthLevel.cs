using BattleLogic.Core.Battle;
using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Depth
{
    /// <summary>
    /// 深度の値を格納するclass
    /// 深度の上限を保管する責任は負わない。
    /// </summary>
    internal sealed class DepthLevel
    {
        private int _value;
        public int Value => _value;
        public DepthLevel(int value)
        {
            if(value < 1)
            {
                throw new ArgumentOutOfRangeException("Invalid value.");
            }
            _value = value;
        }
        public DepthLevel AddDepthValue(int addValue)
        {
            int newValue = _value + addValue;

            return new DepthLevel(newValue);
        }

        public DepthLevel DecreaseDepthValue(int reduceValue)
        {
            int newValue = _value - reduceValue;
            if (newValue < 1)
            {
                newValue = 1;
            }
            return new DepthLevel(newValue);
        }

        public DepthLevel ChangeDepthValue(int changeValue)
        {
            return new DepthLevel(changeValue);
        }

        public bool IsAtLeast(DepthLevel depthDefinition)
        {
            return Value >= depthDefinition.Value;
        }
    }
}
