using BattleLogic.Core.Cards;
using BattleLogic.Core.Battle.Turn;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter
{
    internal interface IActionLegalityFilter
    {
        bool Allows(CardInstance card);
    }
}
