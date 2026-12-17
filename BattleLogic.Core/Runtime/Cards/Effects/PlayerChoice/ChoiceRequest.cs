using BattleLogic.Core.Battle.Turn.RequestAnswer;

namespace BattleLogic.Core.Cards.Effects.PlayerChoice
{
    public abstract record ChoiceRequest(int Id, ChoiceKind Kind)
    {
        public abstract bool Accepts(ChoiceAnswer answer);
    }
}