using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Rule;
using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse
{
    internal class EstablishmentDefault : IEstablishment
    {
        public EstablishmentResult IsEstablishment(BattleState state, CardInstance card)
        {
            TargetNumber target = state.CurrentTargetNumber;
            FieldTopNumber field = state.FieldCards.ReadTopNumber();
            CardNumber cardValue = card.CardDefinition.Number;

            var matched = new List<Formation>();
            var term = new List<FormationTerm>();

            int sum     = field.FieldValue + cardValue.ID;
            int foldSum = Fold(sum); 
            int diff    = field.FieldValue - cardValue.ID;
            int absDiff = Math.Abs(diff);
            int mul     = field.FieldValue * cardValue.ID;
            int foldMul = Fold(mul);

            if (foldSum == target.Target)
            {
                matched.Add(Formation.Sum);
                term.Add(new FormationTerm(Formation.Sum, sum, foldSum));
            }
            if(absDiff == target.Target)
            {
                matched.Add(Formation.Subtraction);
                term.Add(new FormationTerm(Formation.Subtraction, absDiff, absDiff));
            }
            if(foldMul == target.Target)
            {
                matched.Add(Formation.Multiplication);
                term.Add(new FormationTerm(Formation.Multiplication, mul, foldMul));
            }
            
            Judge judge = matched.Count == 0 ? Judge.Failure : Judge.Success;
            return new EstablishmentResult(judge, matched, term, field);
            
        }

        private int Fold(int value) => value % 5;
    }
}
