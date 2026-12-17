using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CPU;
using BattleLogic_sandbox.Runner;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **1戦が画面でどういう形になるか**を出す。強さではなく「見せる1戦」の下見。
    ///
    /// 動機: ポートフォリオで1戦を通して見せる。何ターンで終わるか、深度はどこまで降りるか、
    /// 相手の手番がどれだけ続くかを、Unity を回さずに seed ごとに見たい。
    /// Unity の Battle シーンは seed 1112・相手は出荷 CPU(11-12 から pimc3)なので、既定はそれに合わせる。
    /// Player は人間の代わり。人間の手の速さは入らない。
    ///
    /// ⚠ **秒数はすべて見積り。**演出の1手の長さ・キャラクターの動き・HP の変化は
    /// ノートの実測値/設定値(下の定数)を足し合わせただけで、重なりや待ちは入っていない。
    /// 実測の正本は Unity の「計測/1手の長さ」と Play Mode の測定。
    /// </summary>
    internal static class MatchShapeBench
    {
        // カード使用演出(式)の1手の長さ。2026-09-29 の実測 → Sessions/2026-09-29_式をイベントにつなぎ…
        private const double OneTerm = 1.15, OneTermFold = 3.15;
        private const double TwoTerms = 1.85, TwoTermsOneFold = 3.85, TwoTermsTwoFolds = 5.85;
        // HP の変化1回(設定値の合計。計測ではない)
        private const double HpChange = 0.85;
        // 相手キャラクターの動き。2026-10-05 の Play Mode 実測(1.5 倍速の前)→ Unity接続メモ §2-20
        private const double Think = 2.94, FirstCard = 3.94, NextCard = 2.47, PutAway = 1.97, Skill = 3.23;

        private sealed class TurnRow
        {
            public int Turn;
            public BattleActor Actor;
            public int DepthBefore, DepthAfter;
            public int PlayerHp, EnemyHp;
            public readonly List<string> Acts = new List<string>();
            public int Cards, Skills, Folds, HpChanges;
            public double CardSeconds;
            public double EnemyMotionSeconds;
        }

        private sealed class Shape
        {
            public int Seed;
            public BattleResultType Result;
            public bool Completed;
            public readonly List<TurnRow> Turns = new List<TurnRow>();
            private TurnRow? _current;
            private int _depth = 1, _playerHp, _enemyHp;
            private bool _hpKnown;

            public void Consume(IReadOnlyList<BattleEvent> events)
            {
                foreach (var e in Flatten(events)) { Take(e); }
            }

            private void Take(BattleEvent e)
            {
                switch (e)
                {
                    case TurnStartedEvent started:
                        _current = new TurnRow
                        {
                            Turn = started.Turn, Actor = started.Actor,
                            DepthBefore = _depth, DepthAfter = _depth,
                            PlayerHp = _playerHp, EnemyHp = _enemyHp,
                        };
                        Turns.Add(_current);
                        break;
                    case CardPlayedEvent card when _current != null:
                        _current.Cards++;
                        int folds = card.FormationTerms.Count(t => t.Raw != t.Value);
                        _current.Folds += folds;
                        _current.CardSeconds += CardSeconds(card.FormationTerms.Count, folds);
                        string ops = card.FormationTerms.Count == 0
                            ? "不成立"
                            : string.Join("", card.FormationTerms.Select(t => t.Raw != t.Value ? $"{t.Op}*" : $"{t.Op}"));
                        // 名前も出す(2026-11-04)。撮る seed を本人が手で打ち直すときの手順書になる
                        _current.Acts.Add($"{card.CardName}[{card.CardNumber}]({ops}){TakePendingAnswers()}");
                        break;
                    case SkillPlayedEvent skill when _current != null:
                        _current.Skills++;
                        _current.Acts.Add($"S:{skill.SkillName}{TakePendingAnswers()}");
                        break;
                    case DepthChangedEvent depth when depth.PreviousDepth != depth.NewDepth:
                        _depth = depth.NewDepth;
                        if (_current != null)
                        {
                            _current.DepthAfter = depth.NewDepth;
                            _current.Acts.Add($"深{depth.PreviousDepth}→{depth.NewDepth}");
                        }
                        break;
                    case HpChangedEvent hp:
                        if (hp.TargetActor == BattleActor.Player) { _playerHp = hp.AfterHp; } else { _enemyHp = hp.AfterHp; }
                        _hpKnown = true;
                        if (_current != null)
                        {
                            if (hp.AfterHp != hp.BeforeHp) { _current.HpChanges++; }
                            _current.PlayerHp = _playerHp;
                            _current.EnemyHp = _enemyHp;
                        }
                        break;
                }
            }

            /// <summary>
            /// 自分の手の答え(捨てる札・深度の向き)を、次に出るカード / スキルの欄に付ける(2026-11-04)。
            /// 答えはイベントに出ないので AiMatchRunner.ObserveActions から受け取る。
            /// 手順書は人が打つ自分の側だけでよいので、相手の答えは見ない(相手の手札の中身も引かない)。
            /// </summary>
            public void TakeAction(BattleView view, BattleActionResult action)
            {
                if (view.CurrentActor != BattleActor.Player) { return; }
                var parts = new List<string>();
                foreach (var answer in action.ChoiceAnswers)
                {
                    switch (answer)
                    {
                        case DiscardAnswer discard:
                            var names = discard.Cards.Select(id =>
                                view.PlayerHand.FirstOrDefault(c => c.Id == id) is { } c ? $"{c.CardName}[{c.CardNumber}]" : "?");
                            parts.Add("捨:" + string.Join("+", names));
                            break;
                        case DepthDirectionAnswer direction:
                            parts.Add(direction.Direction == DepthDirection.Dive ? "向:潜る" : "向:浮く");
                            break;
                    }
                }
                _pendingAnswers = parts.Count == 0 ? "" : "{" + string.Join(" ", parts) + "}";
            }

            private string _pendingAnswers = "";

            private string TakePendingAnswers()
            {
                string taken = _pendingAnswers;
                _pendingAnswers = "";
                return taken;
            }

            public void InitHp(int player, int enemy)
            {
                if (_hpKnown) { return; }
                _playerHp = player; _enemyHp = enemy;
            }

            public void Close()
            {
                foreach (var row in Turns.Where(r => r.Actor == BattleActor.Enemy))
                {
                    double motion = Think + PutAway + row.Skills * Skill;
                    if (row.Cards > 0) { motion += FirstCard + (row.Cards - 1) * NextCard; }
                    row.EnemyMotionSeconds = motion;
                }
            }

            /// <summary>エンカウントの最大深度(「深N到達」の N)。下の MaxDepth はこの試合で届いた深さ。</summary>
            public int EncounterMaxDepth = 4;

            public int MaxDepth => Turns.Count == 0 ? 1 : Turns.Max(t => Math.Max(t.DepthBefore, t.DepthAfter));
            public int DepthMoves => Turns.Sum(t => t.Acts.Count(a => a.StartsWith("深")));
            public int FirstTurnAt(int depth) =>
                Turns.FirstOrDefault(t => t.DepthAfter >= depth)?.Turn ?? -1;
            public double Seconds(BattleActor actor) => Turns.Where(t => t.Actor == actor)
                .Sum(t => t.CardSeconds + t.HpChanges * HpChange + t.EnemyMotionSeconds);
        }

        private static IEnumerable<BattleEvent> Flatten(IReadOnlyList<BattleEvent> events)
        {
            foreach (var e in events)
            {
                yield return e;
                if (e.Events != null)
                {
                    foreach (var child in Flatten(e.Events)) { yield return child; }
                }
            }
        }

        private static double CardSeconds(int terms, int folds)
        {
            if (terms >= 2) { return folds == 0 ? TwoTerms : folds == 1 ? TwoTermsOneFold : TwoTermsTwoFolds; }
            return folds == 0 ? OneTerm : OneTermFold;
        }

        public static void Run(int baseSeed, int matches, string playerCpu, string enemyCpu, TextWriter output)
        {
            var runner = new AiMatchRunner(CpuCatalog.Create(playerCpu), CpuCatalog.Create(enemyCpu));
            var shapes = new List<Shape>();
            for (int i = 0; i < matches; i++)
            {
                var shape = new Shape();
                shape.InitHp(100, 100);
                runner.Observe(shape.Consume);
                runner.ObserveActions(shape.TakeAction);
                var result = runner.RunOne(baseSeed + i);
                shape.Seed = result.Seed;
                shape.Result = result.Result;
                shape.Completed = result.IsCompleted;
                shape.EncounterMaxDepth = result.Stats.MaxDepth;
                shape.Close();
                shapes.Add(shape);
            }
            runner.Observe(null);
            runner.ObserveActions(null);

            output.WriteLine($"===== --shape Player={playerCpu} vs Enemy={enemyCpu} / seed {baseSeed}..{baseSeed + matches - 1} =====");
            output.WriteLine("※ 秒は見積り(演出の実測・設定値の足し算。人間の考える時間・ドロー・深度の補間・待機の差し込みは入らない)");
            output.WriteLine();

            if (matches == 1) { PrintTrace(shapes[0], output); output.WriteLine(); }

            // 最大深度はエンカウントで決まる(以前は 4 の決め打ち。深度4なら見出しも中身も以前と同じ)。
            int deepest = shapes.Count == 0 ? 4 : shapes.Max(s => s.EncounterMaxDepth);
            output.WriteLine($"seed  結果        ターン  最大深度  深{deepest}到達  深度移動  P枚/技  E枚/技  畳み  P演出秒  E演出秒");
            foreach (var s in shapes)
            {
                var p = s.Turns.Where(t => t.Actor == BattleActor.Player).ToList();
                var e = s.Turns.Where(t => t.Actor == BattleActor.Enemy).ToList();
                int atDeepest = s.FirstTurnAt(deepest);
                output.WriteLine(
                    $"{s.Seed,-5} {s.Result,-11} {s.Turns.Count,5}  {s.MaxDepth,7}  {(atDeepest < 0 ? "-" : "T" + atDeepest),6}  {s.DepthMoves,7}  " +
                    $"{p.Sum(t => t.Cards),3}/{p.Sum(t => t.Skills),-2}  {e.Sum(t => t.Cards),3}/{e.Sum(t => t.Skills),-2}  {s.Turns.Sum(t => t.Folds),4}  " +
                    $"{s.Seconds(BattleActor.Player),7:F0}  {s.Seconds(BattleActor.Enemy),7:F0}");
            }

            var done = shapes.Where(s => s.Completed).ToList();
            if (done.Count > 1)
            {
                output.WriteLine();
                var turns = done.Select(s => s.Turns.Count).OrderBy(x => x).ToList();
                output.WriteLine($"ターン数 中央 {turns[turns.Count / 2]} / 最小 {turns.First()} / 最大 {turns.Last()}");
                for (int d = 2; d <= deepest; d++)
                {
                    int reached = done.Count(s => s.MaxDepth >= d);
                    output.WriteLine($"深度{d}に届いた試合 {reached}/{done.Count}");
                }
                foreach (var g in done.GroupBy(s => s.Result).OrderBy(g => g.Key))
                {
                    output.WriteLine($"結果 {g.Key}: {g.Count()}");
                }
                var enemyTurn = done.SelectMany(s => s.Turns.Where(t => t.Actor == BattleActor.Enemy))
                    .Select(t => t.CardSeconds + t.HpChanges * HpChange + t.EnemyMotionSeconds).OrderBy(x => x).ToList();
                if (enemyTurn.Count > 0)
                {
                    output.WriteLine($"相手の手番1回(見積り・1.5倍速の前) 中央 {enemyTurn[enemyTurn.Count / 2]:F1} 秒 / 上位1割 {enemyTurn[enemyTurn.Count * 9 / 10]:F1} 秒");
                }
            }
        }

        private static void PrintTrace(Shape s, TextWriter output)
        {
            output.WriteLine("T   手番    深度    HP(P/E)   手 (* = 畳み)                                   演出秒");
            foreach (var t in s.Turns)
            {
                string depth = t.DepthBefore == t.DepthAfter ? $"{t.DepthAfter}" : $"{t.DepthBefore}→{t.DepthAfter}";
                double sec = t.CardSeconds + t.HpChanges * HpChange + t.EnemyMotionSeconds;
                string acts = t.Acts.Count == 0 ? "(何もせず終了)" : string.Join(" ", t.Acts);
                output.WriteLine($"{t.Turn,-3} {t.Actor,-7} {depth,-6} {t.PlayerHp,3}/{t.EnemyHp,-3}   {acts,-48} {sec,5:F1}");
            }
            output.WriteLine($"結果 {s.Result}");
        }
    }
}
