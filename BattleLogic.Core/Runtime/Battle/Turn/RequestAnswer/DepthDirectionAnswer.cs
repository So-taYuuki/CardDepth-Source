using BattleLogic.Core.CardUse.ValueObjects;

namespace BattleLogic.Core.Battle.Turn.RequestAnswer
{
    public sealed record DepthDirectionAnswer(int RequestId, DepthDirection Direction)
        : ChoiceAnswer(RequestId);
}