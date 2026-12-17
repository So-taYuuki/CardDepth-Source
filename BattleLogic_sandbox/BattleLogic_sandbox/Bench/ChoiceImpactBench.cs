using BattleLogic_sandbox.Runner;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **「どれを出すか」に演算上の意味があるかの計測。**
    ///
    /// 出した札の値が、そのまま次の場のトップになる。場のトップが変われば
    /// 相手が出せる枚数が変わる(実測で 1.2〜4.1 枚と3倍以上振れる)。
    /// つまり「低い値を置いて相手を締める」という手は**理屈の上では存在する**。
    ///
    /// 知りたいのは、それが
    ///   (1) 存在するのに見えていない  → UI で直す話
    ///   (2) そもそも選べるほど振れない → ルールで直す話
    /// のどちらかということ。**ここを取り違えるとエフェクトを作り込んでも解決しない。**
    ///
    /// 近似: 相手の次の手番の幅は「今の相手の手札」と「今の T」で見積もる。
    /// 実際には間にドローと深度変化が挟まるので、**傾向を見る道具**であって厳密値ではない。
    ///
    /// ⚠ 検査ツールなので敵手札の中身を読む。**CPU の評価関数からこの経路を使わないこと。**
    /// </summary>
    internal static class ChoiceImpactBench
    {
        /// <summary>正本は BattleLogic.Core/Runtime/CardUse/Establishment.cs。向こうを変えたらここも。</summary>
        private static bool Matches(int field, int card, int target)
            => (field + card) % 5 == target
               || Math.Abs(field - card) == target
               || (field * card) % 5 == target;

        public static void Run(int baseSeed, int matches, TextWriter output, string cpuName)
        {
            var tally = new Tally();
            for (int i = 0; i < matches; i++) { RunOne(baseSeed + i, cpuName, tally); }

            output.WriteLine($"baseSeed={baseSeed} / matches={matches} / cpu={cpuName}");
            output.WriteLine();
            tally.Print(output);
        }

        private static void RunOne(int seed, string cpuName, Tally tally)
        {
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(SandboxEncounter.Id, "debug_skill001", (ulong)seed));
            var cpu = CpuAgent.Create(cpuName);

            while (true)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                var request = start.BattleActionRequest;

                bool isPlayer = view.CurrentActor == BattleActor.Player;
                var opponentHand = isPlayer ? view.EnemyHand : view.PlayerHand;

                // 判断点ごとに観測する。1ターンに複数回あるので、
                // 見る view と相手手札もその都度取り直す。
                var end = TurnLoop.Play(
                    facade,
                    request,
                    r =>
                    {
                        var now = facade.CreateView();
                        var hand = now.CurrentActor == BattleActor.Player
                            ? now.EnemyHand
                            : now.PlayerHand;
                        var a = cpu.Play(r, now, facade);
                        tally.Observe(now, r, hand, a.ChoiceId);
                        return a;
                    });
                if (end is BattleFinishedResult) { return; }
            }
        }

        private sealed class Tally
        {
            public int Mismatches;

            private int _turns, _turnsWithChoice;
            private readonly SortedDictionary<int, int> _spreadHistogram = new SortedDictionary<int, int>();
            private long _spreadTotal;

            // 実際の選択が、相手を締める観点で何番目だったか
            private int _pickedTightest, _pickedLoosest, _pickedMiddle;
            private long _actualOpponentWidth, _bestOpponentWidth, _worstOpponentWidth;

            // 出した値 → 相手の次の幅
            private readonly SortedDictionary<int, (int count, long width)> _byPlayedValue
                = new SortedDictionary<int, (int, long)>();

            public void Observe(
                BattleView view, BattleActionRequest request,
                IReadOnlyList<CardView> opponentHand, int choiceId)
            {
                _turns++;

                var plays = request.BattleActionRequests.OfType<PlayCardActionChoice>().ToList();
                if (plays.Count == 0) { return; }

                var ownHand = view.CurrentActor == BattleActor.Player
                    ? view.PlayerHand : view.EnemyHand;

                // 合法手のカード値を集める(同じ値が複数枚あっても、場のトップとしては同じ)
                var values = new List<int>();
                foreach (var play in plays)
                {
                    var card = ownHand.FirstOrDefault(c => c.Id.Equals(play.CardId));
                    if (card == null) { Mismatches++; continue; }
                    values.Add(card.CardNumber);
                }
                if (values.Count == 0) { return; }

                // その値を置いたとき、相手が次に出せる枚数
                int WidthAfter(int placed)
                    => opponentHand.Count(c => Matches(placed, c.CardNumber, view.CurrentTarget));

                var distinct = values.Distinct().ToList();
                var widths = distinct.Select(WidthAfter).ToList();
                int best = widths.Min();     // 相手を一番締める
                int worst = widths.Max();

                var chosen = plays.FirstOrDefault(p => p.ChoiceId == choiceId);
                if (chosen == null) { return; }   // パス / スキル
                var chosenCard = ownHand.FirstOrDefault(c => c.Id.Equals(chosen.CardId));
                if (chosenCard == null) { return; }

                int actual = WidthAfter(chosenCard.CardNumber);
                _byPlayedValue.TryGetValue(chosenCard.CardNumber, out var slot);
                _byPlayedValue[chosenCard.CardNumber] = (slot.count + 1, slot.width + actual);

                // 「選べた」と言えるのは、置ける値が2種類以上あるときだけ
                if (distinct.Count < 2) { return; }

                _turnsWithChoice++;
                int spread = worst - best;
                _spreadTotal += spread;
                _spreadHistogram.TryGetValue(spread, out var n);
                _spreadHistogram[spread] = n + 1;

                _actualOpponentWidth += actual;
                _bestOpponentWidth += best;
                _worstOpponentWidth += worst;

                if (actual == best) { _pickedTightest++; }
                else if (actual == worst) { _pickedLoosest++; }
                else { _pickedMiddle++; }
            }

            public void Print(TextWriter output)
            {
                output.WriteLine("---- 「どれを出すか」は相手の幅を動かすか ----");
                if (Mismatches > 0)
                {
                    output.WriteLine($"  ⚠ 合法手と手札の突き合わせに失敗: {Mismatches} 件");
                }
                output.WriteLine($"  総手番 {_turns}");
                output.WriteLine($"  置ける値が2種類以上あった手番: {_turnsWithChoice}"
                                 + $" ({Pct(_turnsWithChoice, _turns)})  ← ここでしか「選べ」ない");
                output.WriteLine();

                output.WriteLine("  [選び方で相手の幅がどれだけ振れるか(最大 - 最小)]");
                foreach (var kv in _spreadHistogram)
                {
                    string note = kv.Key == 0 ? "  ← どれを出しても相手は同じ" : "";
                    output.WriteLine($"    {kv.Key} 枚差: {kv.Value,6} 回"
                                     + $" ({Pct(kv.Value, _turnsWithChoice),6}){note}");
                }
                output.WriteLine($"    平均 {(double)_spreadTotal / Math.Max(_turnsWithChoice, 1):F2} 枚");
                output.WriteLine();

                output.WriteLine("  [実際の選択が相手をどれだけ締めたか]");
                output.WriteLine($"    一番締まる値を選んだ: {Pct(_pickedTightest, _turnsWithChoice)}");
                output.WriteLine($"    一番緩む値を選んだ  : {Pct(_pickedLoosest, _turnsWithChoice)}");
                output.WriteLine($"    その間              : {Pct(_pickedMiddle, _turnsWithChoice)}");
                output.WriteLine($"    相手の幅  実際 {Avg(_actualOpponentWidth):F2}"
                                 + $" / 最善なら {Avg(_bestOpponentWidth):F2}"
                                 + $" / 最悪なら {Avg(_worstOpponentWidth):F2}");
                output.WriteLine();

                output.WriteLine("  [出した値 → 相手が次に出せる枚数]");
                foreach (var kv in _byPlayedValue)
                {
                    output.WriteLine($"    値 {kv.Key}: {kv.Value.count,6} 回 / 相手の幅 平均 "
                                     + $"{(double)kv.Value.width / Math.Max(kv.Value.count, 1):F2} 枚");
                }
            }

            private double Avg(long total) => (double)total / Math.Max(_turnsWithChoice, 1);
            private static string Pct(long part, long whole)
                => whole == 0 ? "-" : $"{100.0 * part / whole:F1}%";
        }
    }
}
