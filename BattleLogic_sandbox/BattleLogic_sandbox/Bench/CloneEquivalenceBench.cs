using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.CPU;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic_sandbox.Runner;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **Clone 方式の正しさの検証。**
    ///
    /// 同じ seed の試合を、探索のロールバック手段だけ差し替えて2回回し、
    /// 「決着」「決着ターン」「打った手の列」が1つも違わないことを確かめる。
    ///
    /// 旧方式(seed から打ち直す ReplayPositionRebuilder)は 500/500 の再現性が実測済みで、
    /// **こちらをオラクルとして扱う**。Clone が同じ手を返すなら、Clone は局面を正しく
    /// 複製できている(取りこぼした可変状態があれば、必ずどこかで手が割れる)。
    ///
    /// 速度も同時に測る。Replay は turn が進むほど打ち直しが伸びるので、
    /// **差は試合の後半ほど開く**。
    /// </summary>
    internal static class CloneEquivalenceBench
    {
        public static void Run(int baseSeed, int matches, System.IO.TextWriter output)
        {
            // 両側とも先読みさせて探索を最大限に働かせる。
            // viewdeep を使うのは deep と同じ重みでありながら読み取り役を要求しないため。
            const string CpuName = "viewdeep";

            output.WriteLine($"---- Clone vs Replay の一致検証 / {CpuName} 同士 {matches} 戦 ----");
            output.WriteLine();

            // ウォームアップ(定義キャッシュと JIT を温める)
            Play(CpuName, baseSeed, useReplay: false, out _, out _);
            Play(CpuName, baseSeed, useReplay: true, out _, out _);

            int agreed = 0;
            var mismatches = new List<string>();

            var cloneWatch = new Stopwatch();
            var replayWatch = new Stopwatch();

            for (int i = 0; i < matches; i++)
            {
                int seed = baseSeed + i;

                cloneWatch.Start();
                var cloneResult = Play(CpuName, seed, useReplay: false,
                    out var cloneHistory, out var cloneFailure);
                cloneWatch.Stop();

                replayWatch.Start();
                var replayResult = Play(CpuName, seed, useReplay: true,
                    out var replayHistory, out var replayFailure);
                replayWatch.Stop();

                string? diff = Compare(
                    cloneResult, cloneHistory, cloneFailure,
                    replayResult, replayHistory, replayFailure);

                if (diff == null)
                {
                    agreed++;
                }
                else if (mismatches.Count < 5)
                {
                    mismatches.Add($"  seed {seed}: {diff}");
                }
            }

            output.WriteLine($"  一致: {agreed} / {matches}");
            foreach (var line in mismatches)
            {
                output.WriteLine(line);
            }
            if (agreed < matches && mismatches.Count >= 5)
            {
                output.WriteLine("  (不一致は先頭5件のみ表示)");
            }
            output.WriteLine();
            output.WriteLine($"  Clone  {cloneWatch.Elapsed.TotalMilliseconds / matches,7:F1} ms/戦");
            output.WriteLine($"  Replay {replayWatch.Elapsed.TotalMilliseconds / matches,7:F1} ms/戦");
            if (cloneWatch.Elapsed.TotalMilliseconds > 0)
            {
                output.WriteLine($"  → {replayWatch.Elapsed.TotalMilliseconds / cloneWatch.Elapsed.TotalMilliseconds,5:F1} 倍速");
            }
            output.WriteLine();

            if (agreed < matches)
            {
                Environment.ExitCode = 1;
            }

            KnowledgeCheck(baseSeed, Math.Max(1, matches / 4), output);
        }

        /// <summary>
        /// **`CpuKnowledge` の2経路が同じ値を出すことの検査。**
        ///
        /// 探索は速度のために `BattleState` から直接組む経路を使い、
        /// 1手読みは `BattleView` 経由のままなので、**片方だけ直すと静かにズレる**。
        /// 情報ポリシーの門が2つになった以上、揃っていることは検査で縛るしかない。
        /// </summary>
        private static void KnowledgeCheck(int baseSeed, int matches, System.IO.TextWriter output)
        {
            output.WriteLine($"---- CpuKnowledge の2経路(View 経由 / State 直読み)の一致検証 ----");

            int compared = 0;
            var mismatches = new List<string>();

            for (int i = 0; i < matches; i++)
            {
                int seed = baseSeed + i;
                var facade = new BattleFacadeFactory().Create(
                    new BattleStartRequest(SandboxEncounter.Id, "debug_skill001", (ulong)seed));
                var cpu = new SimpleCpuActionSelector();

                while (true)
                {
                    BattleFlowResult.TurnStartResult start;
                    try
                    {
                        start = (BattleFlowResult.TurnStartResult)facade.BeginTurn();
                    }
                    catch (Exception)
                    {
                        break;
                    }

                    var view = facade.CreateView();
                    var request = start.BattleActionRequest;
                    bool aborted = false;

                    // 1ターンに複数回行動するので、**判断点ごとに**照合する。
                    while (true)
                    {
                        // 両方のアクターぶん見る。手番でない側もズレていないか確かめる。
                        foreach (var actor in new[] { BattleActor.Player, BattleActor.Enemy })
                        {
                            compared++;
                            string fromView = Digest(CpuKnowledge.From(view, actor));
                            string fromState = Digest(CpuKnowledge.From(facade.State, actor));
                            if (fromView != fromState && mismatches.Count < 5)
                            {
                                mismatches.Add(
                                    $"  seed {seed} turn {view.Turn} {actor}:\n"
                                    + $"    view : {fromView}\n"
                                    + $"    state: {fromState}");
                            }
                        }

                        var answer = cpu.Play(new CpuTurnContext(
                            request, view, view.CurrentActor, null));

                        try
                        {
                            var acted = facade.SubmitAction(answer);
                            if (acted is not BattleFlowResult.ContinueTurnResult cont) { break; }
                            request = cont.BattleActionRequest;
                            view = facade.CreateView();
                        }
                        catch (Exception)
                        {
                            aborted = true;
                            break;
                        }
                    }

                    if (aborted) { break; }

                    try
                    {
                        if (facade.EndTurn() is BattleFlowResult.BattleFinishedResult) { break; }
                    }
                    catch (Exception)
                    {
                        break;
                    }
                }
            }

            output.WriteLine($"  一致: {compared - mismatches.Count} / {compared} 局面");
            foreach (var line in mismatches)
            {
                output.WriteLine(line);
            }
            output.WriteLine();

            if (mismatches.Count > 0)
            {
                Environment.ExitCode = 1;
            }
        }

        private static string Digest(CpuKnowledge k)
        {
            var sb = new StringBuilder();
            sb.Append("t").Append(k.Turn)
              .Append(" d").Append(k.Depth)
              .Append(" tg").Append(k.Target)
              .Append(" top").Append(k.FieldTopNumber)
              .Append(" hp").Append(k.SelfHp).Append('/').Append(k.OpponentHp)
              .Append(" max").Append(k.SelfMaxHp).Append('/').Append(k.OpponentMaxHp)
              .Append(" opp").Append(k.OpponentHandCount)
              .Append(" deck").Append(k.DeckCount)
              .Append(" field").Append(k.FieldCount)
              .Append(" cd").Append(k.SelfSkillCooldown).Append('/').Append(k.OpponentSkillCooldown)
              .Append(" mine").Append(k.IsSelfTurn ? 1 : 0)
              .Append(" life").Append(k.SelfEffectLifetimeTotal)
              .Append('/').Append(k.OpponentEffectLifetimeTotal)
              .Append(" reach");

            for (int i = 0; i < k.DepthReached.Count; i++)
            {
                sb.Append(k.DepthReached[i] ? '1' : '0');
            }

            // 踏破の印は me 基準(自分/相手)なので、**手番でない側でもズレないか**がここで効く。
            sb.Append(" mark");
            for (int i = 0; i < k.SelfDepthBreakThrough.Count; i++)
            {
                sb.Append(k.SelfDepthBreakThrough[i] ? '1' : '0');
            }
            sb.Append('/');
            for (int i = 0; i < k.OpponentDepthBreakThrough.Count; i++)
            {
                sb.Append(k.OpponentDepthBreakThrough[i] ? '1' : '0');
            }

            sb.Append(" hand");
            foreach (var card in k.SelfHand)
            {
                sb.Append(',').Append(card.Id.Value).Append('#').Append(card.CardNumber);
            }

            // 手札の実質値は IR 経由なので、そこまで含めて突き合わせる。
            sb.Append(" pot");
            foreach (var potential in k.SelfHandPotential())
            {
                sb.Append(',').Append(potential.NetValue);
            }

            return sb.ToString();
        }

        private static MatchResult Play(
            string cpuName,
            int seed,
            bool useReplay,
            out IReadOnlyList<BattleActionResult> history,
            out string? failure)
        {
            var runner = new AiMatchRunner(
                CpuCatalog.Create(cpuName),
                CpuCatalog.Create(cpuName),
                logDirectory: null,
                continueOnError: true,
                useReplayRebuilder: useReplay);

            var result = runner.RunOne(seed);
            history = runner.LastHistory;
            failure = result.Failure;
            return result;
        }

        /// <summary>
        /// 食い違いを1行で返す。**一致していれば null。**
        /// failure も「完走なら null」なので、両方 null 許容で受ける。
        /// </summary>
        private static string? Compare(
            MatchResult a, IReadOnlyList<BattleActionResult> aHistory, string? aFailure,
            MatchResult b, IReadOnlyList<BattleActionResult> bHistory, string? bFailure)
        {
            if (aFailure != bFailure)
            {
                return $"落ち方が違う clone=[{aFailure ?? "完走"}] replay=[{bFailure ?? "完走"}]";
            }
            if (a.Result != b.Result)
            {
                return $"決着が違う clone={a.Result} replay={b.Result}";
            }
            if (a.Turn != b.Turn)
            {
                return $"決着ターンが違う clone={a.Turn} replay={b.Turn}";
            }
            if (aHistory.Count != bHistory.Count)
            {
                return $"手数が違う clone={aHistory.Count} replay={bHistory.Count}";
            }

            for (int i = 0; i < aHistory.Count; i++)
            {
                string left = Digest(aHistory[i]);
                string right = Digest(bHistory[i]);
                if (left != right)
                {
                    return $"{i + 1}手目で割れた clone={left} replay={right}";
                }
            }

            return null;
        }

        /// <summary>
        /// 手を文字列に潰す。record の == は使えない
        /// (DiscardAnswer が持つのはリストなので参照比較になる)。
        /// </summary>
        internal static string Digest(BattleActionResult action)
        {
            var sb = new StringBuilder();
            sb.Append(action.ChoiceId);

            foreach (var answer in action.ChoiceAnswers)
            {
                sb.Append('|').Append(answer.RequestId).Append(':');
                switch (answer)
                {
                    case DiscardAnswer discard:
                        sb.Append("discard");
                        foreach (var card in discard.Cards)
                        {
                            sb.Append(',').Append(card.Value);
                        }
                        break;

                    case DepthDirectionAnswer depth:
                        sb.Append("depth,").Append(depth.Direction);
                        break;

                    default:
                        // 新種の回答が増えたら黙って同一扱いにしない。
                        sb.Append("unknown,").Append(answer.GetType().Name);
                        break;
                }
            }

            return sb.ToString();
        }
    }
}
