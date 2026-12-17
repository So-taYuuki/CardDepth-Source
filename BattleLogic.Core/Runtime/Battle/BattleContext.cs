using BattleLogic.Core.Runtime.Rule;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BattleLogic.Core.Battle
{
    /// <summary>
    /// バトル1回ぶんの乱数。**BattleState が持つ**(= 局面の一部)。
    ///
    /// 以前は EncounterDefinition 側に置いていたが、それだと局面を複製しても
    /// 乱数だけ本番と共有されてしまう。乱数の使用箇所は DeckState のシャッフル2つだけで、
    /// このゲームのランダム性はそこにしか無い = **複製した局面の未来は山札の並びで決まる**。
    /// </summary>
    internal class BattleContext
    {
        private readonly ulong _battleSeed;
        private readonly Pcg32 _random;

        public ulong BattleSeed => _battleSeed;
        public Pcg32 Random => _random;

        public BattleContext(ulong battleSeed)
        {
            _battleSeed = battleSeed;
            _random = new Pcg32(battleSeed);
        }

        private BattleContext(ulong battleSeed, Pcg32 random)
        {
            _battleSeed = battleSeed;
            _random = random;
        }

        /// <summary>乱数の状態ごと複製する。</summary>
        public BattleContext Clone() => new BattleContext(_battleSeed, _random.Clone());
    }
}
