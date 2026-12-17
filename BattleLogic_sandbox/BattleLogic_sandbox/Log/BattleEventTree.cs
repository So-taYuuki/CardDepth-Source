using System.Collections.Generic;
using BattleLogic.Core.Battle.ForUnity.Event;

namespace BattleLogic_sandbox.Log
{
    /// <summary>
    /// BattleFlowResult.Events は平坦なリストに見えて、実際は木。
    /// 深さを数えながら前順で歩く。
    ///
    /// **2026-08-25 以前は「どのイベントが入れ子を持つか」の switch をここに置いていた。**
    /// `BattleEvent.Events` が基底に上がって型が構造を持つようになったので、
    /// その知識はここから消えた。入れ子イベントを足しても**ここを直す必要はない**
    /// (基底のコンストラクタを通るしかないので、足し忘れが起きない)。
    /// </summary>
    internal static class BattleEventTree
    {
        public static IEnumerable<(BattleEvent Event, int Depth)> Flatten(
            IReadOnlyList<BattleEvent> events, int depth = 1)
        {
            if (events == null) { yield break; }

            foreach (var battleEvent in events)
            {
                if (battleEvent == null) { continue; }

                yield return (battleEvent, depth);

                foreach (var child in Flatten(battleEvent.Events, depth + 1))
                {
                    yield return child;
                }
            }
        }
    }
}
