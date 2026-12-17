using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.Turn.TurnActionCount
{
    internal class ActionCount
    {
        private readonly ActionCountDefinition _maxCount;
        private int _currentCount;
        public int CurrentCount => _currentCount;
        public ActionCount(ActionCountDefinition actionCountDefinition)
        {
            _maxCount = actionCountDefinition;
        }

        //1ターン内の使用できるカード数を1引く
        public void SubCount()
        {
            _currentCount--;
        }

        //使用回数のチェック。使用できるならtrue
        public bool Judge()
        {
            return _currentCount > 0;
        }

        public void SetCount(int count)
        {
            _currentCount = count;
        }

        public void ResetCount()
        {
            _currentCount = _maxCount.MaxCount;
        }

        public ActionCount Clone()
        {
            var newCount = new ActionCount(_maxCount);
            newCount.SetCount(_currentCount);
            return newCount;
        }
    }
}
