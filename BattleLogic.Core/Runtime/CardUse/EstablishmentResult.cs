using BattleLogic.Core.Rule;
using BattleLogic.Core.Rule.TargetNumber;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.CardUse
{
    internal class EstablishmentResult
    {
        private readonly Judge _judgeType;
        private readonly List<Formation> _formationType;
        private readonly List<FormationTerm> _formationTerms;
        private readonly FieldTopNumber _fieldTop;

        public Judge JudgeType => _judgeType;
        public IReadOnlyList<Formation> FormationTypes => _formationType;
        public IReadOnlyList<FormationTerm> FormationTerms => _formationTerms;
        public FieldTopNumber FieldTopNumber => _fieldTop;

        public EstablishmentResult(
            Judge judge, 
            IEnumerable<Formation> formation,
            IEnumerable<FormationTerm> formationTerms,
            FieldTopNumber fieldTop)
        {
            _judgeType = judge;
            _formationType = formation.ToList();
            _formationTerms = formationTerms.ToList();
            _fieldTop = fieldTop;
        }


    }
    internal enum Judge
    {
        Success,
        Failure,
    }
}
