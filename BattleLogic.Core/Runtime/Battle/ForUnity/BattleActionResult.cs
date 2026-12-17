using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BattleLogic.Core.Battle.Turn.RequestAnswer;

namespace BattleLogic.Core.Battle.ForUnity
{
    public class BattleActionResult
    {
        public int ChoiceId { get; }
        public IReadOnlyList<ChoiceAnswer> ChoiceAnswers { get; }

        public BattleActionResult(
            int choiceId,
            IEnumerable<ChoiceAnswer> choiceAnswers)
        {
            ChoiceId = choiceId;
            ChoiceAnswers = choiceAnswers.ToList();
        }
    }
}
