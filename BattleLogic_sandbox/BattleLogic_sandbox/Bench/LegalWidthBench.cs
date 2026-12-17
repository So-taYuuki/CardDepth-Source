using BattleLogic_sandbox.Runner;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using BattleLogic.Core.Runtime.Battle.ForUnity.EffectText;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **「1ターンに何が選べるか」を数える。**強さではなく<b>選択肢の幅</b>の計測。
    ///
    /// 動機: 手で遊んで「面白くない」となったとき、原因の候補が
    /// 「プールが狭い」「ダメージが出ない」「使いたい時に使えない」「パスが無意味」に割れた。
    /// これらは <see cref="BattleLogic.Core.CardUse.EstablishmentDefault"/> の
    /// <c>F+C==T / |F-C|==T / F*C==T</c> という成立判定1箇所から出ている疑いがあるので、
    /// **ルールを触る前に現状の数字を取る**。写像を変えたあとの前後比較の基準になる。
    ///
    /// ⚠ これは検査ツールなので <see cref="BattleView"/> を全部読む(敵手札の中身も見る)。
    ///    CPU の情報ポリシーとは無関係。**評価関数からこの経路を使わないこと。**
    /// </summary>
    internal static class LegalWidthBench
    {
        public static void Run(int baseSeed, int matches, TextWriter output, IReadOnlyList<string> cpuNames)
        {
            output.WriteLine($"baseSeed={baseSeed} / matches={matches}");
            output.WriteLine();
            output.WriteLine("---- 1ターンに何が選べるか(選択肢の幅) ----");

            foreach (var name in cpuNames)
            {
                var tally = new Tally();
                for (int i = 0; i < matches; i++) { RunOne(baseSeed + i, name, tally); }
                output.WriteLine();
                tally.Print(name, output);
            }
        }

        private static void RunOne(int seed, string cpuName, Tally tally)
        {
            var facade = new BattleFacadeFactory().Create(
                new BattleStartRequest(SandboxEncounter.Id, "debug_skill001", (ulong)seed));
            var cpu = CpuAgent.Create(cpuName);

            // 「パスの次の自分のターンは改善したか」を見るため、手番ごとに前回値を持つ
            var previousLegal = new Dictionary<BattleActor, int>();
            var previousWasPass = new Dictionary<BattleActor, bool>();

            while (true)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                var request = start.BattleActionRequest;

                var actor = view.CurrentActor;
                var hand = actor == BattleActor.Player ? view.PlayerHand : view.EnemyHand;

                tally.Observe(view, request, hand);

                if (previousWasPass.TryGetValue(actor, out var wasPass) && wasPass)
                {
                    tally.ObservePassOutcome(previousLegal[actor], CountPlayable(request));
                }
                previousLegal[actor] = CountPlayable(request);
                previousWasPass[actor] = CountPlayable(request) == 0;

                // 幅の観測は**ターン開始時のまま**にしてある。
                // §9 の守る数字(パス率 / 出せる枚数)がその粒度で測られているので、
                // 判断点ごとに数えると過去の値と比べられなくなる。
                bool firstAction = true;
                var end = TurnLoop.Play(
                    facade,
                    request,
                    r =>
                    {
                        var a = cpu.Play(r, facade.CreateView(), facade);
                        if (firstAction)
                        {
                            tally.ObservePlayed(view, r, hand, a.ChoiceId);
                            firstAction = false;
                        }
                        return a;
                    });
                if (end is BattleFinishedResult) { return; }
            }
        }

        private static int CountPlayable(BattleActionRequest request)
            => request.BattleActionRequests.Count(c => c is PlayCardActionChoice);

        /// <summary>
        /// 成立判定の再計算。**Core を触らずに公開値(F / C / T)だけから復元する。**
        /// 内部実装と食い違ったら <see cref="Tally.Mismatches"/> に出るので、黙ってズレない。
        ///
        /// ⚠ **正本は <c>BattleLogic.Core/Runtime/CardUse/Establishment.cs</c>。**
        ///    向こうを変えたらここも変える。実際 2026-08-27 に和と積へ法5の畳みが入ったとき、
        ///    ここが古いままで矛盾 1937 件が出た(= 警告が正しく働いた)。
        ///    差は値域が 0〜5 に収まるので畳んでいない。向こうも同じ。
        /// </summary>
        private static (bool sum, bool sub, bool mul) Formations(int field, int card, int target)
            => ((field + card) % 5 == target,
                Math.Abs(field - card) == target,
                (field * card) % 5 == target);

        /// <summary>
        /// **その札が「和・積・差ライダー」を持っているか。**
        /// 持っていない札は、何個の演算で成立していようと結果が変わらない
        /// (= どの演算で出すかを宣言させても意思決定にならない)。
        ///
        /// 判定は効果テキストの IR(<c>CardView.Effects</c>)を歩いて
        /// <c>cond.applied.*</c> を探す。**カード定義を直に読まないのは、
        /// 条件が入れ子効果の中にも付くから**(Children の下まで見る必要がある)。
        /// キーの正本は <c>EffectText/EffectFactBuilder/ConditionFactBuilder.cs</c>。
        /// </summary>
        private static (bool sum, bool sub, bool mul) Riders(CardView card)
        {
            bool sum = false, sub = false, mul = false;
            void Walk(IReadOnlyList<EffectFact> facts)
            {
                foreach (var fact in facts)
                {
                    foreach (var condition in fact.Conditions)
                    {
                        if (condition.Key == "cond.applied.sum") { sum = true; }
                        if (condition.Key == "cond.applied.sub") { sub = true; }
                        if (condition.Key == "cond.applied.mul") { mul = true; }
                    }
                    Walk(fact.Children);
                }
            }
            Walk(card.Effects);
            return (sum, sub, mul);
        }

        /// <summary>
        /// **宣言が意思決定になるか。**成立した演算のうち少なくとも1つにライダーが付いていれば、
        /// 「その演算を宣言する / しない」で結果が変わる。
        /// 呼び出し側で「2つ以上成立」を確かめてから使う(1つなら選べない)。
        /// </summary>
        private static bool IsDecisive(CardView card, bool sum, bool sub, bool mul)
        {
            var rider = Riders(card);
            return (sum && rider.sum) || (sub && rider.sub) || (mul && rider.mul);
        }

        private sealed class Tally
        {
            public int Mismatches;

            private int _turns;
            private long _handTotal, _legalTotal;
            private readonly int[] _legalHistogram = new int[20];
            private readonly SortedDictionary<int, int> _targetHistogram = new SortedDictionary<int, int>();
            private readonly SortedDictionary<int, int> _depthHistogram = new SortedDictionary<int, int>();
            private readonly SortedDictionary<int, (int turns, long legal)> _byFieldTop
                = new SortedDictionary<int, (int, long)>();

            // 手札のうち各演算が成立している枚数(のべ)
            private long _availSum, _availSub, _availMul;
            // 「その演算が1枚でも成立していたターン」の数
            private int _turnsWithSum, _turnsWithSub, _turnsWithMul;
            // 算術は通るのに合法手に出てこなかった枚数(深度縛り / 手札不足など別の門)
            private long _arithmeticButBlocked;

            // 実際に出したカードで成立していた演算
            private int _playedSum, _playedSub, _playedMul, _playedCards;

            // --- 成立演算数の分布(「どの演算で出すか」を宣言させる案の判断材料) ---
            // 添字 = 同時に成立していた演算の数(1〜3)。0 は出せない札なので数えない。
            private readonly long[] _handEstCount = new long[4];    // 算術が通った手札(のべ)
            private readonly int[] _playedEstCount = new int[4];    // 実際に出した札
            // 出した札の組み合わせ(2つ以上のときだけ)
            private int _playedSumSub, _playedSumMul, _playedSubMul, _playedAll;
            // ライダー(和・積・差で発火する効果)を持つ札
            private int _playedWithRider;
            // **宣言が意思決定になる札** = 2つ以上成立 かつ 成立した演算のどれかにライダーが付いている
            private int _playedDecisive;
            // 手札側で同じ条件を満たす札が1枚でもあったターン
            private int _turnsWithDecisiveOption;

            private int _passTurns, _skillAvailableTurns;
            private int _passFollowUps, _passFollowUpsImproved;

            public void Observe(
                BattleView view, BattleActionRequest request, IReadOnlyList<CardView> hand)
            {
                _turns++;

                int legal = request.BattleActionRequests.Count(c => c is PlayCardActionChoice);
                _handTotal += hand.Count;
                _legalTotal += legal;
                _legalHistogram[Math.Min(legal, _legalHistogram.Length - 1)]++;

                Bump(_targetHistogram, view.CurrentTarget);
                Bump(_depthHistogram, view.Depth);

                _byFieldTop.TryGetValue(view.FieldTopNumber, out var slot);
                _byFieldTop[view.FieldTopNumber] = (slot.turns + 1, slot.legal + legal);

                if (legal == 0) { _passTurns++; }
                if (request.BattleActionRequests.Any(c => c is SkillActionChoice)) { _skillAvailableTurns++; }

                bool anySum = false, anySub = false, anyMul = false;
                int arithmeticOk = 0;
                bool anyDecisive = false;
                foreach (var card in hand)
                {
                    var (sum, sub, mul) = Formations(
                        view.FieldTopNumber, card.CardNumber, view.CurrentTarget);
                    if (sum) { _availSum++; anySum = true; }
                    if (sub) { _availSub++; anySub = true; }
                    if (mul) { _availMul++; anyMul = true; }
                    int established = (sum ? 1 : 0) + (sub ? 1 : 0) + (mul ? 1 : 0);
                    if (established == 0) { continue; }

                    arithmeticOk++;
                    _handEstCount[established]++;
                    if (established >= 2 && IsDecisive(card, sum, sub, mul)) { anyDecisive = true; }
                }
                if (anyDecisive) { _turnsWithDecisiveOption++; }
                if (anySum) { _turnsWithSum++; }
                if (anySub) { _turnsWithSub++; }
                if (anyMul) { _turnsWithMul++; }

                // 合法手は「算術が通った札」の部分集合のはず。逆なら再計算が間違っている。
                if (legal > arithmeticOk) { Mismatches++; }
                else { _arithmeticButBlocked += arithmeticOk - legal; }
            }

            public void ObservePlayed(
                BattleView view, BattleActionRequest request,
                IReadOnlyList<CardView> hand, int choiceId)
            {
                var chosen = request.BattleActionRequests
                    .OfType<PlayCardActionChoice>()
                    .FirstOrDefault(c => c.ChoiceId == choiceId);
                if (chosen == null) { return; }   // パスかスキル

                var card = hand.FirstOrDefault(c => c.Id.Equals(chosen.CardId));
                if (card == null) { return; }

                var (sum, sub, mul) = Formations(
                    view.FieldTopNumber, card.CardNumber, view.CurrentTarget);
                _playedCards++;
                if (sum) { _playedSum++; }
                if (sub) { _playedSub++; }
                if (mul) { _playedMul++; }

                int established = (sum ? 1 : 0) + (sub ? 1 : 0) + (mul ? 1 : 0);
                _playedEstCount[Math.Min(established, 3)]++;

                if (sum && sub && mul) { _playedAll++; }
                else if (sum && sub) { _playedSumSub++; }
                else if (sum && mul) { _playedSumMul++; }
                else if (sub && mul) { _playedSubMul++; }

                var rider = Riders(card);
                if (rider.sum || rider.sub || rider.mul) { _playedWithRider++; }
                if (established >= 2 && IsDecisive(card, sum, sub, mul)) { _playedDecisive++; }
            }

            public void ObservePassOutcome(int legalWhenPassed, int legalNow)
            {
                _passFollowUps++;
                if (legalNow > legalWhenPassed) { _passFollowUpsImproved++; }
            }

            public void Print(string cpuName, TextWriter output)
            {
                output.WriteLine($"  == {cpuName} ==  ({_turns} ターン)");
                if (Mismatches > 0)
                {
                    output.WriteLine($"  ⚠ 成立判定の再計算が合法手と矛盾: {Mismatches} 件。計測を信用しないこと");
                }

                output.WriteLine($"  手札枚数           平均 {Avg(_handTotal):F2}");
                output.WriteLine($"  出せる枚数         平均 {Avg(_legalTotal):F2}  "
                                 + $"(手札の {Percent(_legalTotal, _handTotal)})");
                output.WriteLine();

                output.WriteLine("  [出せる枚数の分布]");
                for (int i = 0; i < _legalHistogram.Length; i++)
                {
                    if (_legalHistogram[i] == 0) { continue; }
                    string label = i == _legalHistogram.Length - 1 ? $"{i}+" : i.ToString();
                    string note = i == 0 ? "  ← パスしかない" : i == 1 ? "  ← 選択の余地なし" : "";
                    output.WriteLine($"    {label,3} 枚: {_legalHistogram[i],6} 回 "
                                     + $"({Percent(_legalHistogram[i], _turns),6}){note}");
                }
                output.WriteLine();

                output.WriteLine("  [成立している演算 / 手札のべ枚数]");
                output.WriteLine($"    和  {_availSum,7} 枚  ({Percent(_availSum, _handTotal),6})"
                                 + $"  1枚でもある turn: {Percent(_turnsWithSum, _turns)}");
                output.WriteLine($"    差  {_availSub,7} 枚  ({Percent(_availSub, _handTotal),6})"
                                 + $"  1枚でもある turn: {Percent(_turnsWithSub, _turns)}");
                output.WriteLine($"    積  {_availMul,7} 枚  ({Percent(_availMul, _handTotal),6})"
                                 + $"  1枚でもある turn: {Percent(_turnsWithMul, _turns)}");
                output.WriteLine();

                output.WriteLine($"  [実際に出した札で成立していた演算 / {_playedCards} 枚]");
                output.WriteLine($"    和  {_playedSum,7} 枚  ({Percent(_playedSum, _playedCards)})");
                output.WriteLine($"    差  {_playedSub,7} 枚  ({Percent(_playedSub, _playedCards)})");
                output.WriteLine($"    積  {_playedMul,7} 枚  ({Percent(_playedMul, _playedCards)})");
                output.WriteLine();

                long handEstTotal = _handEstCount[1] + _handEstCount[2] + _handEstCount[3];
                output.WriteLine($"  [同時に成立していた演算の数 / 算術が通った手札 {handEstTotal} 枚(のべ)]");
                for (int i = 1; i <= 3; i++)
                {
                    output.WriteLine($"    {i} 個: {_handEstCount[i],7} 枚 "
                                     + $"({Percent(_handEstCount[i], handEstTotal),6})");
                }
                output.WriteLine($"    平均 {WeightedAvg(_handEstCount, handEstTotal)} 個");
                output.WriteLine();

                output.WriteLine($"  [同時に成立していた演算の数 / 実際に出した {_playedCards} 枚]");
                for (int i = 1; i <= 3; i++)
                {
                    output.WriteLine($"    {i} 個: {_playedEstCount[i],7} 枚 "
                                     + $"({Percent(_playedEstCount[i], _playedCards),6})");
                }
                int playedMulti = _playedEstCount[2] + _playedEstCount[3];
                output.WriteLine($"    2個以上: {playedMulti,4} 枚 ({Percent(playedMulti, _playedCards)})"
                                 + "  ← 宣言させるなら選択が発生する母数");
                output.WriteLine($"      和+差 {_playedSumSub} / 和+積 {_playedSumMul} / "
                                 + $"差+積 {_playedSubMul} / 3つとも {_playedAll}");
                output.WriteLine();

                output.WriteLine("  [宣言が意思決定になるか(ライダーが付いているか)]");
                output.WriteLine($"    ライダー持ちを出した       {_playedWithRider,6} 枚 "
                                 + $"({Percent(_playedWithRider, _playedCards)})");
                output.WriteLine($"    2個以上成立 かつ 該当ライダー {_playedDecisive,4} 枚 "
                                 + $"({Percent(_playedDecisive, _playedCards)})  ← **結果が変わる札**");
                output.WriteLine($"    手札に上記が1枚でもあった turn {Percent(_turnsWithDecisiveOption, _turns)}");
                output.WriteLine();

                output.WriteLine("  [ターゲット T]");
                foreach (var kv in _targetHistogram)
                {
                    output.WriteLine($"    T={kv.Key}: {kv.Value,6} 回 ({Percent(kv.Value, _turns)})");
                }
                output.WriteLine("  [深度]");
                foreach (var kv in _depthHistogram)
                {
                    output.WriteLine($"    深度{kv.Key}: {kv.Value,6} 回 ({Percent(kv.Value, _turns)})");
                }
                output.WriteLine();

                output.WriteLine("  [場のトップ別の「出せる枚数」]");
                foreach (var kv in _byFieldTop)
                {
                    output.WriteLine($"    F={kv.Key}: {kv.Value.turns,6} 回 / 平均 "
                                     + $"{Avg2(kv.Value.legal, kv.Value.turns)} 枚");
                }
                output.WriteLine();

                output.WriteLine($"  算術は通るが出せなかった札  のべ {_arithmeticButBlocked} 枚"
                                 + $" (深度縛り / 手札不足など別の門)");
                output.WriteLine($"  スキルが選べたターン        {Percent(_skillAvailableTurns, _turns)}");
                output.WriteLine($"  パス(出せる札が0)           {_passTurns} 回 "
                                 + $"({Percent(_passTurns, _turns)})");
                if (_passFollowUps > 0)
                {
                    output.WriteLine($"  パスの次の自分の手番で増えた {_passFollowUpsImproved} / {_passFollowUps}"
                                     + $" ({Percent(_passFollowUpsImproved, _passFollowUps)})");
                }
            }

            private static void Bump(SortedDictionary<int, int> map, int key)
            {
                map.TryGetValue(key, out var n);
                map[key] = n + 1;
            }

            private double Avg(long total) => _turns == 0 ? 0 : (double)total / _turns;
            private static string Avg2(long total, int count)
                => count == 0 ? "0.00" : ((double)total / count).ToString("F2");
            private static string WeightedAvg(long[] histogram, long total)
            {
                if (total == 0) { return "0.00"; }
                long sum = 0;
                for (int i = 0; i < histogram.Length; i++) { sum += i * histogram[i]; }
                return ((double)sum / total).ToString("F2");
            }

            private static string Percent(long part, long whole)
                => whole == 0 ? "-" : $"{100.0 * part / whole:F1}%";
        }
    }
}
