using BattleLogic.Core.Cards;
using BattleLogic.Core.Battle.Turn;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter
{
    internal sealed class LockToNumberFilter : IActionLegalityFilter
    {
        private readonly int _lockedNumber;
        public int LockToNumber => _lockedNumber;

        public LockToNumberFilter(int lockedNumber)
        {
            _lockedNumber = lockedNumber;  
        } 

        public bool Allows(CardInstance card)
            => card.CardDefinition.Number.ID == _lockedNumber;
    }
}
