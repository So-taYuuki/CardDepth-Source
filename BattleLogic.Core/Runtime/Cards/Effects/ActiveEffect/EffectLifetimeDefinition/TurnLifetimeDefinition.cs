using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeDefinition
{
    internal class TurnLifetimeDefinition : EffectLifetimeDefinition
    {
        public int Count { get; }
        public TurnType Type { get; }
        public TurnLifetimeDefinition(int count, TurnType type)
        {
            if(count <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
            Count = count;
            Type = type;
        }

        public override ActiveEffectLifetime CreateLifetime()
        {
            ActiveEffectLifetime activeLifeTime = Type switch
            {
                TurnType.Own => new OwnTurnLifetime(Count),
                TurnType.Opponent => new OpponentTurnLifetime(Count),
                TurnType.Every => new EveryTurnLifetime(Count),
                _ => throw new ArgumentOutOfRangeException(nameof(Count)),
            };
            return activeLifeTime;
        }
    }

    public enum TurnType
    {
        Own,
        Opponent,
        Every,
    }
}
