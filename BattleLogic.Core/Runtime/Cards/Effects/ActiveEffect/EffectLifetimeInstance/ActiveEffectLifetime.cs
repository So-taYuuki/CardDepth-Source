using BattleLogic.Core.CardUse.ValueObjects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance
{
    internal abstract class ActiveEffectLifetime
    {
        public abstract bool IsExpired { get; }
        public abstract int Remaining();
        public virtual void OnTurnEnd(ActorType actorType) { }
        public virtual void OnApplied() { }

        /// <summary>
        /// 残り寿命ごと複製する。**ActiveEffect 系で唯一の可変状態がここ**なので、
        /// 局面の複製はこのメソッドを起点にした深いコピーになる。
        /// abstract にしてあるのは、新しい寿命の種類が増えたときに
        /// 複製を書き忘れると**コンパイルが通らなくする**ため
        /// (virtual + 既定実装だと、黙って寿命を共有する複製ができてしまう)。
        /// </summary>
        public abstract ActiveEffectLifetime Clone();
    }
}
