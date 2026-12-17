using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    internal sealed class EffectFact
    {
        public string Key { get; init; }

        // 数量を持たない効果(NullifyDamage 等)は null のまま
        public AmountFact Amount { get; init; }

        // 以下3つは「無い」を null ではなく空リストで表す。
        // Describer と AllKeys が無条件に foreach で回すので、null を作らせない。
        public IReadOnlyList<ConditionFact> Conditions { get; init; }
            = Array.Empty<ConditionFact>();
        public IReadOnlyList<EffectFact> Children { get; init; }
            = Array.Empty<EffectFact>();
        public IReadOnlyList<LifetimeFact> Lifetime { get; init; }
            = Array.Empty<LifetimeFact>();
    }
}
