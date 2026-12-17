using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.CardUse
{
    public sealed class FormationTerm
    {
        public Formation Op { get; }
        public int Raw { get; }     //畳む前
        public int Value { get; }   //畳んだ後

        //Unity側からは作成しないようにinternal
        internal FormationTerm(Formation op, int raw, int value)
        {
            Op = op;
            Raw = raw;
            Value = value;
        }
    }
}
