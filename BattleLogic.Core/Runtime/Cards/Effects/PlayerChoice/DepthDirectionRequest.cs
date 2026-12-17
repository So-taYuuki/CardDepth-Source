using BattleLogic.Core.Battle.Turn.RequestAnswer;

namespace BattleLogic.Core.Cards.Effects.PlayerChoice
{
    public sealed record DepthDirectionRequest(int Id)
        : ChoiceRequest(Id, ChoiceKind.DepthDirection)
    {
        public override bool Accepts(ChoiceAnswer answer)
        {
            if(answer is not DepthDirectionAnswer)
            {
                return false;
            }
            return true;
        }
    }
}