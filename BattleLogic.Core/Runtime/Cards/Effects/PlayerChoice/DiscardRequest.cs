using BattleLogic.Core.Battle.Turn.RequestAnswer;
using System.Collections.Generic;
using System.Linq;

namespace BattleLogic.Core.Cards.Effects.PlayerChoice
{
    public sealed record DiscardRequest(
        int Id, 
        int Count,
        IReadOnlyList<CardInstanceId> Candidates)
        : ChoiceRequest(Id, ChoiceKind.SelectHandCards)
    {
        public override bool Accepts(ChoiceAnswer answer)
        {
            bool isValid = 
                answer is DiscardAnswer discardAnswer
                && discardAnswer.Cards.Count() == Count
                && discardAnswer.Cards.Distinct().Count() == Count
                && discardAnswer.Cards.All(c => Candidates.Contains(c));
            return isValid;
        }
    }
}