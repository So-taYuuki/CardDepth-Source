using BattleLogic.Core.Cards;
using BattleLogic.Core.Runtime.Battle.ForUnity.EffectText;
using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity
{
    public sealed class CardView
    {
        public CardInstanceId Id { get; }
        public string CardName { get; }
        public int CardNumber { get; }

        // Unity用
        public string EffectText { get; }
        //Cpuなどロジック内部用
        internal IReadOnlyList<EffectFact> Effects { get; }

        internal CardView(
            CardInstanceId id, 
            string cardName, 
            int cardNumber,
            string effectText,
            IReadOnlyList<EffectFact> effects)
        {
            Id = id;
            CardName = cardName;
            CardNumber = cardNumber;
            EffectText = effectText;
            Effects = effects;
        }
    }
}
