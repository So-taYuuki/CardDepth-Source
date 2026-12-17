using System.Collections.Generic;
using BattleLogic.Core.Cards;

namespace BattleLogic.Core.Battle.Turn.RequestAnswer
{
    public sealed record DiscardAnswer(
        int RequestId, 
        IReadOnlyList<CardInstanceId> Cards)
        : ChoiceAnswer(RequestId);
}