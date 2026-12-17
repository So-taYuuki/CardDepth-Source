using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BattleLogic.Core.CardUse;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public sealed class CardPlayedEvent : BattleEvent
    {
        public BattleActor Actor { get; }
        public int CardInstanceId { get; }
        public string CardName { get; }
        public int CardNumber { get; }
        public int FieldTopNumber { get; }
        public bool IsPlaying { get; }
        public IReadOnlyList<Formation> FormationTypes { get; }
        public IReadOnlyList<FormationTerm> FormationTerms { get; }

        public CardPlayedEvent(
            BattleActor actor, 
            int cardInstanceId, 
            string cardName, 
            int cardNumber,
            int fieldTopNumber,
            int turn,
            bool isPlaying,
            IReadOnlyList<BattleEvent> events,
            IReadOnlyList<Formation> formations,
            IReadOnlyList<FormationTerm> formationTerms)
            :base(BattleEventType.CardPlayed, turn, events)
        {
            Actor = actor;
            CardInstanceId = cardInstanceId;
            CardName = cardName;
            CardNumber = cardNumber;
            FieldTopNumber = fieldTopNumber;
            IsPlaying = isPlaying;
            FormationTypes = formations;
            FormationTerms = formationTerms;
        }
    }
}
