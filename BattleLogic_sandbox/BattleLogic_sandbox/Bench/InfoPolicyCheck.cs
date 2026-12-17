using System;
using System.Collections.Generic;
using System.Text;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Cards;
using BattleLogic.Core.CPU;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.Runtime.Rule;

namespace BattleLogic_sandbox.Bench
{
    /// <summary>
    /// **情報ポリシーの検査。**
    ///
    /// 数手読みが入ってから、情報ポリシーの守り方が変わった。
    /// 以前は「1手しか進まない」という**構造**が保証していたが、いまは
    /// 「探索は決定化した局面しか触らない」という**規律**になっている。
    /// 規律は破れるので、検査で縛る。
    ///
    /// 検査の形:
    ///   同じ局面から、**隠された部分(相手の手札 ∪ 山札)だけを並べ替えた**変種を作り、
    ///   CPU に打たせて**同じ手を返すか**を見る。
    ///
    ///   見えていない情報に依存していないなら、並べ替えても手は変わらないはず。
    ///   変わったなら、その CPU は隠された情報を使っている。
    ///
    /// 期待される結果:
    ///   pimc*   … 全局面一致(決定化しているので隠された並びを見ていない)
    ///   search* … **一致しない**(相手の実際の手札を使って読んでいる = カンニング)
    ///   deep 等 … 全局面一致(1手読みは相手の手番に進まない)
    ///
    /// **search* が不一致になるのは仕様どおり。** この検査は「カンニングしている CPU を
    /// 検出できること」も同時に確かめている(全部一致するなら検査自体が効いていない)。
    /// </summary>
    internal static class InfoPolicyCheck
    {
        private static string EncounterId => BattleLogic_sandbox.Runner.SandboxEncounter.Id;
        private const string PlayerSkillId = "debug_skill001";

        /// <summary>期待どおりに振る舞うべき CPU と、カンニングが露見するべき CPU。</summary>
        // OpponentOptions は出荷では 0(無効)だが、**有効にしたときに検査を素通りしない**よう
        // ここに有効な変種を1つ置いておく。材料は場のトップとターゲットだけのはずなので、
        // 隠された並びを変えても手は変わらない = 一致していなければならない。
        private static readonly string[] MustNotPeek =
            { "deep", "pimc3", "pimc5", "tune:OpponentOptions=32",
              // 踏破の印。両者ぶんの印は深度が動いた事実から追える公開情報なので、
              // 隠された並びを変えても手が変わってはいけない。
              "tune:DepthBreakThrough=5",
              // 深度別の重み。実効重みの経路が土台と別なので、こちらも通しておく。
              "tune:DepthBreakThrough3=-8,DepthBreakThrough4=8",
              // ターン内を全部読む試験用の口(2026-10-16)。ターン内で引いたカードは
              // 切り直した山から来るので、隠された並びを変えても手が変わってはいけない。
              "search:turns=1,samples=8,inturn=2000",
              // 相手の手番と深い自分の手番の読み方の試験用の口(2026-11-12)。相手は切り直した手札で読むので、
              // 隠された並びを変えても手が変わってはいけない。
              "search:turns=3,samples=8,opp=1,sort=1",
              // 深度6版の支配の項(2026-11-01)。材料は深度と印だけ。
              // 既定のエンカウント(最大深度4)では項が 0 になるので、--encounter depth6_001 でも回すこと。
              "deep6", "pimc3d6", "pimc5d6" };
        private static readonly string[] ExpectedToPeek = { "search3", "search5" };

        public static void Run(int baseSeed, int matches, System.IO.TextWriter output)
        {
            output.WriteLine("---- 情報ポリシーの検査(隠された並びを変えても手が変わらないか) ----");
            output.WriteLine();

            foreach (var name in MustNotPeek)
            {
                var result = Probe(name, baseSeed, matches);
                bool ok = result.Diverged == 0;
                output.WriteLine(
                    $"  {name,-8} 一致 {result.Agreed,4} / {result.Compared,4} 局面  "
                    + (ok ? "OK" : $"**{result.Diverged} 局面で手が変わった = 隠された情報を見ている**"));
                if (!ok) { Environment.ExitCode = 1; }
            }

            output.WriteLine();
            output.WriteLine("  (以下はカンニングしている前提の CPU。**不一致が出るのが正常**)");
            foreach (var name in ExpectedToPeek)
            {
                var result = Probe(name, baseSeed, matches);
                bool detected = result.Diverged > 0;
                output.WriteLine(
                    $"  {name,-8} 一致 {result.Agreed,4} / {result.Compared,4} 局面  "
                    + (detected
                        ? $"検出できた({result.Diverged} 局面で手が変わった)"
                        : "**全部一致した = 検査が効いていない**"));
                if (!detected) { Environment.ExitCode = 1; }
            }

            output.WriteLine();
        }

        private sealed class Result
        {
            public int Compared;
            public int Agreed;
            public int Diverged;
        }

        private static Result Probe(string cpuName, int baseSeed, int matches)
        {
            var result = new Result();
            var cpu = CpuCatalog.Create(cpuName);

            for (int m = 0; m < matches; m++)
            {
                int seed = baseSeed + m;
                var facade = new BattleFacadeFactory().Create(
                    new BattleStartRequest(EncounterId, PlayerSkillId, (ulong)seed));
                var driver = new SimpleCpuActionSelector();

                while (true)
                {
                    BattleFlowResult.TurnStartResult start;
                    try
                    {
                        start = (BattleFlowResult.TurnStartResult)facade.BeginTurn();
                    }
                    catch (Exception) { break; }

                    var view = facade.CreateView();
                    var me = view.CurrentActor;
                    var request = start.BattleActionRequest;
                    bool aborted = false;

                    // 1ターンに複数回行動するので、**判断点ごとに**照合する。
                    while (true)
                    {
                        // 分岐が1つしかない局面は、何を見ていても手が変わらないので数えない。
                        if (request.BattleActionRequests.Count > 1)
                        {
                            Compare(cpu, facade, request, view, me, seed, result);
                        }

                        var answer = driver.Play(new CpuTurnContext(
                            request, view, me, null));
                        try
                        {
                            var acted = facade.SubmitAction(answer);
                            if (acted is not BattleFlowResult.ContinueTurnResult cont) { break; }
                            request = cont.BattleActionRequest;
                            view = facade.CreateView();
                        }
                        catch (Exception) { aborted = true; break; }
                    }

                    if (aborted) { break; }

                    try
                    {
                        if (facade.EndTurn() is BattleFlowResult.BattleFinishedResult) { break; }
                    }
                    catch (Exception) { break; }
                }
            }

            return result;
        }

        private static void Compare(
            ICpuActionSelector cpu,
            BattleFacade facade,
            BattleActionRequest request,
            BattleView view,
            BattleActor me,
            int seed,
            Result result)
        {
            // 変種A: そのまま。変種B: 隠された部分だけ並べ替える。
            var plain = facade.CloneForSearch();
            var shuffled = facade.CloneForSearch();
            ReshuffleHidden(shuffled.State, me, new Pcg32((ulong)seed * 7919UL + 13UL));

            var a = Ask(cpu, plain, request, view, me);
            var b = Ask(cpu, shuffled, request, view, me);
            if (a == null || b == null) { return; }

            result.Compared++;
            if (a == b) { result.Agreed++; } else { result.Diverged++; }
        }

        /// <summary>
        /// この局面で CPU が返す手のダイジェスト。**打てずに落ちたら null**
        /// (呼び出し側はその局面を比較対象から外す)。
        /// </summary>
        private static string? Ask(
            ICpuActionSelector cpu,
            BattleFacade position,
            BattleActionRequest request,
            BattleView view,
            BattleActor me)
        {
            try
            {
                var answer = cpu.Play(new CpuTurnContext(
                    request,
                    position.CreateView(),
                    me,
                    new ClonePositionRebuilder(position)));
                return Digest(answer);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// 隠された部分(相手の手札 ∪ 山札)だけを並べ替える。**枚数は変えない。**
        /// 自分の手札 / 場 / HP / 深度 / スキルCD / 継続効果は一切触らない
        /// = **CPU が見てよい情報は全部そのまま**。
        /// </summary>
        private static void ReshuffleHidden(BattleState state, BattleActor me, Pcg32 rng)
        {
            var opponent = me == BattleActor.Player ? state.EnemyState : state.PlayerState;
            int handCount = opponent.HandOfCards.Count;

            var pool = new List<CardInstance>(handCount + state.DeckState.Count);
            var hand = new List<CardInstance>(opponent.HandOfCards);
            foreach (var card in hand)
            {
                opponent.RemoveUseCard(card.CardId, state);
                pool.Add(card);
            }
            while (state.DeckState.Count > 0) { pool.Add(state.DeckState.DrawTop()); }

            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = (int)rng.NextUInt((uint)(i + 1));
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            for (int i = 0; i < handCount; i++) { opponent.AddHandOfCards(pool[i]); }
            for (int i = handCount; i < pool.Count; i++) { state.DeckState.AddTop(pool[i]); }
        }

        private static string Digest(BattleActionResult action)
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
                        sb.Append("unknown,").Append(answer.GetType().Name);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
