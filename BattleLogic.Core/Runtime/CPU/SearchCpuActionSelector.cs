using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using System;
using System.Collections.Generic;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 数手読み。**BattleState.Clone が入って初めて成立する CPU**。
    ///
    /// 読む単位は「ターン」。
    ///   Turns=1 … 自分のターンだけ (= LookaheadCpuActionSelector と同じ)
    ///   Turns=2 … 自分 → 相手の返し。**自分の手が呼び込む反撃が見える**
    ///   Turns=3 … 自分 → 相手の返し → 自分の次。**場に残す数字の効き目が見える**
    ///
    /// 評価は「根の局面と葉の局面の差」で取る。1手読みの評価関数をそのまま使えて、
    /// しかも与ダメ / 被ダメが線の全体で積み上がる(相手の反撃も被ダメとして入る)。
    /// Turns=1 のときは 1手読みと同じ点になる。
    ///
    /// **情報ポリシーは determinize で切り替わる。**
    ///
    /// 相手のターンをシミュレートする以上、相手の合法手を作るのに手札の中身が要る。
    ///   determinize = false … 相手の**実際の**手札を使う = **カンニング**。
    ///                         出荷できる CPU ではなく「多手読みの上限」を測る道具
    ///                         → CpuCatalog の "search2" / "search3" / "search5"
    ///   determinize = true  … 探索前に未知領域を切り直す(→ Determinizer)。
    ///                         相手の手札も山札の並びも見ない
    ///                         → CpuCatalog の "pimc3" / "pimc5"
    ///
    /// 切り直した局面を samples 個ぶん読んで平均を取る(PIMC)。
    ///
    /// なお**山札の覗き見はどちらでも起きない**。引いたカードを枚数としてしか数えない
    /// WeightedEvaluator の防壁が、深く読んでも効いたままだから。
    /// </summary>
    internal sealed class SearchCpuActionSelector : ICpuActionSelector
    {
        private readonly WeightedEvaluator _evaluator;
        private readonly ActionExpander _expander;
        private readonly ICpuActionSelector _fallback;
        private readonly int _turns;
        private readonly int _beam;
        private readonly int _samples;
        private readonly bool _determinize;

        /// <summary>
        /// ターン内を埋めるときに何候補まで試すか。**コストの上限を決める定数。**
        /// 埋める手は読みの本体ではないので、ここを絞っても線の形は変わらない。
        /// </summary>
        private const int PlayOutScanCap = 4;

        /// <summary>
        /// 0 なら今のまま(ターン内は貪欲)。正なら**自分のターン内を全部読む**試験用の口で、
        /// 手順がこの数を超えたら貪欲に戻す。2026-10-16 に「ターン内を読む価値があるか」を測るために足した。
        /// </summary>
        private readonly int _inTurnLeafCap;

        /// <summary>
        /// 相手の手番の読み方。**試験用の口**(2026-11-12 に「深さが効かないのはゲームの性質か、相手の読みが粗いからか」を
        /// 切り分けるために足した)。出荷の pimc3 は 0 のまま。
        ///   0 … 今まで通り。1手目をその場の1手読み(ターンを閉じない点)で選び、残りを貪欲に埋める
        ///   1 … 自分の根(turns=1)と同じ形。全部の1手目について残りを貪欲に埋めてターンを閉じ、
        ///       相手の視点の点が最大の手筋を取る
        /// </summary>
        private readonly int _opponentModel;

        /// <summary>
        /// 根より深い自分の手番の候補の選び方。**試験用の口**(2026-11-12)。出荷の pimc3 は false のまま。
        ///   false … 今まで通り。展開した順の先頭 beam 件だけ伸ばす
        ///   true  … 根と同じ形。全部の候補を1ターンぶん打って点を付け、上位 beam 件を伸ばす
        /// </summary>
        private readonly bool _sortDeepNodes;

        /// <summary>直近の判断の内訳。デバッグ用。</summary>
        public IReadOnlyList<Score> LastScores => _lastScores;
        private List<Score> _lastScores = new List<Score>();

        public string Name { get; }

        /// <param name="turns">読むターン数。1 で1手読みと同じ。</param>
        /// <param name="beam">
        /// 深く読む候補の数。1手読みの点で並べ替えて上位だけ伸ばす。
        /// 分岐は p90 が19・p99 が50 あるので、これが無いと p99 の局面で
        /// ノード数が3桁跳ねる。
        /// </param>
        /// <param name="samples">
        /// 決定化のサンプル数。1 だと切り直しは1回だけで、平均が効かない。
        /// </param>
        /// <param name="determinize">
        /// 未知領域を切り直すか。**false だと相手の実際の手札を使って読む(= カンニング)**。
        /// 上限の測定用にだけ false にする。
        /// </param>
        public SearchCpuActionSelector(
            WeightedEvaluator evaluator,
            int turns,
            int beam = 8,
            ActionExpander expander = null,
            ICpuActionSelector fallback = null,
            string name = "search",
            int samples = 1,
            bool determinize = false,
            int inTurnLeafCap = 0,
            int opponentModel = 0,
            bool sortDeepNodes = false)
        {
            if (turns < 1) { throw new ArgumentOutOfRangeException(nameof(turns)); }
            if (beam < 1) { throw new ArgumentOutOfRangeException(nameof(beam)); }
            if (samples < 1) { throw new ArgumentOutOfRangeException(nameof(samples)); }
            if (inTurnLeafCap < 0) { throw new ArgumentOutOfRangeException(nameof(inTurnLeafCap)); }
            if (opponentModel < 0 || opponentModel > 1) { throw new ArgumentOutOfRangeException(nameof(opponentModel)); }

            _opponentModel = opponentModel;
            _sortDeepNodes = sortDeepNodes;

            _inTurnLeafCap = inTurnLeafCap;
            _evaluator = evaluator;
            _turns = turns;
            _beam = beam;
            _samples = samples;
            _determinize = determinize;
            _expander = expander ?? new ActionExpander();
            _fallback = fallback ?? new SimpleCpuActionSelector();
            Name = name;
        }

        public BattleActionResult Play(CpuTurnContext context)
        {
            _lastScores = new List<Score>();

            var choices = context.Request.BattleActionRequests;
            if (context.Rebuilder == null || choices.Count == 0)
            {
                return _fallback.Play(context);
            }

            var candidates = _expander.Expand(choices);
            if (candidates.Count == 0) { return _fallback.Play(context); }
            if (candidates.Count == 1) { return candidates[0]; }

            var root = context.Knowledge();

            // ---- 1段目: サンプルごとに全候補を1手ぶん進めて点を付ける ----
            //
            // 決定化するときは**サンプルごとに未知領域を切り直す**。
            // 候補の一覧はサンプル間で共通でよい(自分の合法手は自分の手札と場だけで決まり、
            // 相手の手札には依存しないため)。
            //
            // ここで作った局面は捨てずに、そのまま深く読む枝の起点として使い回す。
            var perSample = new List<List<Branch>>(_samples);
            var shallowTotal = new long[candidates.Count];
            var shallowCount = new int[candidates.Count];

            for (int s = 0; s < _samples; s++)
            {
                long t0 = CpuProfile.Start();
                var sampleRoot = context.Rebuilder.Rebuild();
                CpuProfile.Stop(CpuProfile.Op.Rebuild, t0);
                if (_determinize)
                {
                    long t1 = CpuProfile.Start();
                    Determinizer.Apply(
                        sampleRoot.State,
                        context.Me,
                        Determinizer.SearchRandom(sampleRoot.State, context.Me, s));
                    CpuProfile.Stop(CpuProfile.Op.Determinize, t1);
                }

                var branches = new List<Branch>(candidates.Count);
                for (int i = 0; i < candidates.Count; i++)
                {
                    var branch = Advance(
                        Clone(sampleRoot), candidates[i], root, context.Me);
                    branches.Add(branch);
                    if (branch != null)
                    {
                        shallowTotal[i] += branch.Value;
                        shallowCount[i]++;
                    }
                }
                perSample.Add(branches);
            }

            // ---- 2段目以降: 上位 _beam 件だけ伸ばす ----
            //
            // **beam の選抜は全サンプルの平均で1回だけ行う。**
            // サンプルごとに選び直すと、深く読んだ候補と浅いままの候補が混ざって
            // 平均が比べものにならなくなる(深い点は相手の反撃が入るぶん系統的に低い)。
            var order = new List<int>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                if (shallowCount[i] > 0) { order.Add(i); }
            }
            if (order.Count == 0) { return candidates[0]; }

            order.Sort((x, y) => Mean(shallowTotal[y], shallowCount[y])
                .CompareTo(Mean(shallowTotal[x], shallowCount[x])));

            if (_turns == 1)
            {
                RecordScores(candidates, perSample, shallowTotal, shallowCount);
                return candidates[order[0]];
            }

            int deepen = Math.Min(_beam, order.Count);
            var deepTotal = new long[candidates.Count];
            var deepCount = new int[candidates.Count];

            for (int k = 0; k < deepen; k++)
            {
                int i = order[k];
                for (int s = 0; s < _samples; s++)
                {
                    var branch = perSample[s][i];
                    if (branch == null) { continue; }

                    deepTotal[i] += branch.Finished
                        ? branch.Value
                        : Continue(branch.Facade, root, context.Me, _turns - 1, ply: 1);
                    deepCount[i]++;
                }
            }

            RecordScores(candidates, perSample, deepTotal, deepCount);

            // 同点は候補の並び順で先に出た方 = 決定的。
            int best = -1;
            long bestValue = long.MinValue;
            for (int k = 0; k < deepen; k++)
            {
                int i = order[k];
                if (deepCount[i] == 0) { continue; }

                long value = Mean(deepTotal[i], deepCount[i]);
                if (best < 0 || value > bestValue || (value == bestValue && i < best))
                {
                    best = i;
                    bestValue = value;
                }
            }

            return best >= 0 ? candidates[best] : candidates[order[0]];
        }

        private static long Mean(long total, int count)
            => count == 0 ? long.MinValue : total / count;

        /// <summary>判断の内訳を残す。ExplainRunner が読む。</summary>
        private void RecordScores(
            List<BattleActionResult> candidates,
            List<List<Branch>> perSample,
            long[] total,
            int[] count)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (count[i] == 0) { continue; }

                // 理由は最初のサンプルのものを代表として持たせる。
                // 点はサンプル平均なので、理由の内訳と一致するとは限らない。
                RatedReason reason = null;
                for (int s = 0; s < perSample.Count && reason == null; s++)
                {
                    reason = perSample[s][i]?.Reason;
                }

                _lastScores.Add(new Score(
                    (int)Mean(total[i], count[i]),
                    reason ?? new RatedReason(new List<string>()),
                    candidates[i]));
            }
        }

        /// <summary>
        /// 1手進めて、根との差で点を付ける。局面は捨てずに Branch に持たせる。
        /// probe は WaitingAction フェイズで渡ってくる契約。
        /// </summary>
        private Branch Advance(
            BattleFacade probe, BattleActionResult action, CpuKnowledge root, BattleActor me)
        {
            try
            {
                var acted = Submit(probe, action);
                var end = _inTurnLeafCap > 0
                    ? PlayOutTurnFull(probe, acted, root, me)
                    : PlayOutTurn(probe, acted);

                bool finished = end is BattleFlowResult.BattleFinishedResult;
                var result = finished
                    ? ((BattleFlowResult.BattleFinishedResult)end).Winner
                    : BattleResultType.Continue;

                int value = Evaluate(probe, root, me, finished, result, ply: 1, out var reason);
                return new Branch(action, probe, value, reason, finished);
            }
            catch (InvalidOperationException)
            {
                // 合法手として提示された手が通らなかった = ロジック側の食い違い。
                // 探索を止める理由にはならないので、この候補だけ捨てる。
                return null;
            }
        }

        /// <summary>
        /// 局面を次のターンへ進める。相手の手番なら1手読みで最善を1本だけ選び、
        /// 自分の手番なら候補を展開して最大を取る。
        /// </summary>
        private int Continue(
            BattleFacade probe, CpuKnowledge root, BattleActor me, int turnsLeft, int ply)
        {
            if (turnsLeft <= 0)
            {
                return Evaluate(probe, root, me, false, BattleResultType.Continue, ply, out _);
            }

            BattleFlowResult.TurnStartResult start;
            try
            {
                long tb = CpuProfile.Start();
                try { start = (BattleFlowResult.TurnStartResult)probe.BeginTurn(); }
                finally { CpuProfile.Stop(CpuProfile.Op.BeginTurn, tb); }
            }
            catch (InvalidOperationException)
            {
                return Evaluate(probe, root, me, false, BattleResultType.Continue, ply, out _);
            }

            var actor = start.BattleActionRequest.Actor;
            var expanded = Expand(start.BattleActionRequest.BattleActionRequests);
            if (expanded.Count == 0)
            {
                return Evaluate(probe, root, me, false, BattleResultType.Continue, ply, out _);
            }

            if (actor != me)
            {
                // 相手の手番。**相手も1手読みで最善を打つ**と仮定して1本だけ進める。
                // ここで分岐させると読みが指数で伸びる割に、相手の指し手の仮定が
                // 当たっている保証は増えない。
                BattleFacade next;
                try
                {
                    BattleFlowResult end;
                    if (_opponentModel == 1 && expanded.Count > 1)
                    {
                        next = ReplyByTurn(probe, actor, expanded, out end);
                        if (next == null)
                        {
                            return Evaluate(probe, root, me, false, BattleResultType.Continue, ply, out _);
                        }
                    }
                    else
                    {
                        var reply = expanded.Count == 1
                            ? expanded[0]
                            : BestImmediate(probe, actor, expanded);
                        next = Clone(probe);
                        end = PlayOutTurn(next, Submit(next, reply));
                    }

                    if (end is BattleFlowResult.BattleFinishedResult finishedResult)
                    {
                        return Evaluate(
                            next, root, me, true, finishedResult.Winner, ply + 1, out _);
                    }
                }
                catch (InvalidOperationException)
                {
                    return Evaluate(probe, root, me, false, BattleResultType.Continue, ply, out _);
                }

                return Continue(next, root, me, turnsLeft - 1, ply + 1);
            }

            if (_sortDeepNodes)
            {
                return OwnNodeSorted(probe, root, me, expanded, turnsLeft, ply);
            }

            // 自分の手番。候補を伸ばして最大を取る。
            int limit = Math.Min(_beam, expanded.Count);
            int best = int.MinValue;

            for (int i = 0; i < limit; i++)
            {
                var child = Clone(probe);
                var branch = Advance(child, expanded[i], root, me);
                if (branch == null) { continue; }

                int value = branch.Finished
                    ? branch.Value
                    : Continue(branch.Facade, root, me, turnsLeft - 1, ply + 1);

                if (value > best) { best = value; }
            }

            return best == int.MinValue
                ? Evaluate(probe, root, me, false, BattleResultType.Continue, ply, out _)
                : best;
        }

        /// <summary>
        /// 相手の手番を自分の根(turns=1)と同じ形で読む(<see cref="_opponentModel"/> = 1)。
        /// 全部の1手目について残りを貪欲に埋めてターンを閉じ、相手の視点で点が最大の局面を返す。
        /// 点は相手のこのターン開始時の局面との差。同点は展開した順で先の方。全部通らなければ null。
        /// </summary>
        private BattleFacade ReplyByTurn(
            BattleFacade probe, BattleActor actor, List<BattleActionResult> expanded,
            out BattleFlowResult end)
        {
            var actorRoot = Know(probe, actor);
            BattleFacade best = null;
            end = null;
            int bestValue = int.MinValue;

            for (int c = 0; c < expanded.Count; c++)
            {
                var child = Clone(probe);
                try
                {
                    var closed = PlayOutTurn(child, Submit(child, expanded[c]));
                    bool finished = closed is BattleFlowResult.BattleFinishedResult;
                    var result = finished
                        ? ((BattleFlowResult.BattleFinishedResult)closed).Winner
                        : BattleResultType.Continue;
                    int value = Eval(
                        new ActionOutcome(actorRoot, Know(child, actor), finished, result), out _);
                    if (best == null || value > bestValue)
                    {
                        best = child;
                        bestValue = value;
                        end = closed;
                    }
                }
                catch (InvalidOperationException)
                {
                    // この候補だけ捨てる
                }
            }
            return best;
        }

        /// <summary>
        /// 根より深い自分の手番を根と同じ形で読む(<see cref="_sortDeepNodes"/>)。
        /// 全部の候補を1ターンぶん打って点を付け、上位 beam 件だけ先を伸ばして最大を取る。
        /// </summary>
        private int OwnNodeSorted(
            BattleFacade probe, CpuKnowledge root, BattleActor me,
            List<BattleActionResult> expanded, int turnsLeft, int ply)
        {
            var branches = new List<(Branch Branch, int Index)>(expanded.Count);
            for (int i = 0; i < expanded.Count; i++)
            {
                var branch = Advance(Clone(probe), expanded[i], root, me);
                if (branch != null) { branches.Add((branch, i)); }
            }
            if (branches.Count == 0)
            {
                return Evaluate(probe, root, me, false, BattleResultType.Continue, ply, out _);
            }

            // 安定な並べ替え(同点は展開した順)
            branches.Sort((x, y) =>
            {
                int byValue = y.Branch.Value.CompareTo(x.Branch.Value);
                return byValue != 0 ? byValue : x.Index.CompareTo(y.Index);
            });

            int limit = Math.Min(_beam, branches.Count);
            int best = int.MinValue;
            for (int k = 0; k < limit; k++)
            {
                var branch = branches[k].Branch;
                int value = branch.Finished
                    ? branch.Value
                    : Continue(branch.Facade, root, me, turnsLeft - 1, ply + 1);
                if (value > best) { best = value; }
            }
            return best;
        }

        /// <summary>
        /// 残りの行動を1手読みで埋めてターンを閉じる。
        ///
        /// 1ターンに複数回行動できるので、候補を1手打っただけではターンが終わらない。
        /// **ターン内の組み合わせはここでは読まない。**読むと ply が
        /// 「ターン数 × 1ターンの行動数」に伸びて、beam では抑えきれない。
        /// ターン内は貪欲、ターンをまたぐ読みは従来どおり、という切り分け。
        /// </summary>
        private BattleFlowResult PlayOutTurn(BattleFacade probe, BattleFlowResult acted)
        {
            while (acted is BattleFlowResult.ContinueTurnResult cont)
            {
                var request = cont.BattleActionRequest;
                var expanded = Expand(request.BattleActionRequests);
                if (expanded.Count == 0) { break; }

                var pick = expanded.Count == 1
                    ? expanded[0]
                    : BestImmediate(probe, request.Actor, expanded, PlayOutScanCap);

                acted = Submit(probe, pick);
            }

            long te = CpuProfile.Start();
            try { return probe.EndTurn(); }
            finally { CpuProfile.Stop(CpuProfile.Op.EndTurn, te); }
        }

        /// <summary>
        /// **試験用**(<see cref="_inTurnLeafCap"/> が正のとき)。残りの行動を全部の手順で試し、
        /// ターンを閉じた後の点が最大の手順で埋める。貪欲(<see cref="PlayOutTurn"/>)と違い、
        /// 1枚目だけでは点の低い「下ごしらえ」の手も拾える。
        /// 手順が上限を超えたら、そのターンは貪欲に戻す(重い尾の局面だけ今までどおり)。
        /// </summary>
        private BattleFlowResult PlayOutTurnFull(
            BattleFacade probe, BattleFlowResult acted, CpuKnowledge root, BattleActor me)
        {
            if (!(acted is BattleFlowResult.ContinueTurnResult cont)) { return probe.EndTurn(); }

            var path = new List<BattleActionResult>();
            var search = new CompletionSearch();
            bool complete = BestCompletion(probe, cont.BattleActionRequest, root, me, path, search);

            if (!complete || search.Best == null) { return PlayOutTurn(probe, acted); }

            // 複製は乱数ごと写しているので、同じ手順を本体に打てば同じ局面になる。
            foreach (var step in search.Best) { probe.SubmitAction(step); }
            return probe.EndTurn();
        }

        private sealed class CompletionSearch
        {
            public List<BattleActionResult> Best;
            public int BestValue = int.MinValue;
            public int Leaves;
        }

        /// <summary>ターンが閉じるまで全部の候補を辿る。上限に当たったら false。</summary>
        private bool BestCompletion(
            BattleFacade probe,
            BattleActionRequest request,
            CpuKnowledge root,
            BattleActor me,
            List<BattleActionResult> path,
            CompletionSearch search)
        {
            var expanded = _expander.Expand(request.BattleActionRequests);
            if (expanded.Count == 0)
            {
                return CloseAndScore(probe.CloneForSearch(), root, me, path, search);
            }

            foreach (var candidate in expanded)
            {
                var child = probe.CloneForSearch();
                BattleFlowResult acted;
                try { acted = child.SubmitAction(candidate); }
                catch (InvalidOperationException) { continue; }

                path.Add(candidate);
                bool ok = acted is BattleFlowResult.ContinueTurnResult next
                    ? BestCompletion(child, next.BattleActionRequest, root, me, path, search)
                    : CloseAndScore(child, root, me, path, search);
                path.RemoveAt(path.Count - 1);

                if (!ok) { return false; }
            }

            return true;
        }

        /// <summary>ターンを閉じて点を付ける。<see cref="Advance"/> と同じ ply 1 の点。</summary>
        private bool CloseAndScore(
            BattleFacade closed,
            CpuKnowledge root,
            BattleActor me,
            List<BattleActionResult> path,
            CompletionSearch search)
        {
            if (++search.Leaves > _inTurnLeafCap) { return false; }

            BattleFlowResult end;
            try { end = closed.EndTurn(); }
            catch (InvalidOperationException) { return true; }

            bool finished = end is BattleFlowResult.BattleFinishedResult;
            var result = finished
                ? ((BattleFlowResult.BattleFinishedResult)end).Winner
                : BattleResultType.Continue;

            int value = Evaluate(closed, root, me, finished, result, ply: 1, out _);
            if (value > search.BestValue)
            {
                search.BestValue = value;
                search.Best = new List<BattleActionResult>(path);
            }
            return true;
        }

        /// <summary>
        /// その場の1手読み。**ターンは終えずに**、行動した直後の局面で点を付ける。
        /// ターンの途中でも呼べる必要があるので、EndTurn を跨がない。
        /// </summary>
        private BattleActionResult BestImmediate(
            BattleFacade probe,
            BattleActor actor,
            List<BattleActionResult> expanded,
            int scanCap = int.MaxValue)
        {
            var actorRoot = Know(probe, actor);

            BattleActionResult best = expanded[0];
            int bestValue = int.MinValue;

            int scan = Math.Min(scanCap, expanded.Count);
            for (int c = 0; c < scan; c++)
            {
                var candidate = expanded[c];
                var trial = Clone(probe);
                try
                {
                    Submit(trial, candidate);

                    var after = Know(trial, actor);
                    int value = Eval(
                        new ActionOutcome(
                            actorRoot, after, false, BattleResultType.Continue),
                        out _);

                    if (value > bestValue)
                    {
                        bestValue = value;
                        best = candidate;
                    }
                }
                catch (InvalidOperationException)
                {
                    // この候補だけ捨てる
                }
            }

            return best;
        }

        /// <summary>
        /// 葉の点。**根との差**で取るので、線の途中で起きたことが全部乗る。
        ///
        /// 決着は ply で割り引く。割り引かないと「今すぐ勝つ」と「3手後に勝つ」が同点になり、
        /// 詰められるのに引き延ばす手が選ばれる。
        /// </summary>
        private int Evaluate(
            BattleFacade probe,
            CpuKnowledge root,
            BattleActor me,
            bool finished,
            BattleResultType result,
            int ply,
            out RatedReason reason)
        {
            var leaf = Know(probe, me);
            int value = Eval(
                new ActionOutcome(root, leaf, finished, result), out reason);

            if (!finished) { return value; }

            int urgency = _evaluator.Weights.WinUrgency * (ply - 1);
            if (value > 0) { return value - urgency; }
            if (value < 0) { return value + urgency; }
            return value;
        }

        // ───── 葉の操作(計測の口。CpuProfile が切なら呼ぶだけ)─────

        private static BattleFacade Clone(BattleFacade facade)
        {
            long t = CpuProfile.Start();
            try { return facade.CloneForSearch(); }
            finally { CpuProfile.Stop(CpuProfile.Op.Clone, t); }
        }

        private static BattleFlowResult Submit(BattleFacade facade, BattleActionResult action)
        {
            CpuProfile.ObserveSubmit(facade, action);
            long t = CpuProfile.Start();
            try { return facade.SubmitAction(action); }
            finally { CpuProfile.Stop(CpuProfile.Op.Submit, t); }
        }

        private List<BattleActionResult> Expand(IReadOnlyList<BattleActionChoice> choices)
        {
            long t = CpuProfile.Start();
            try { return _expander.Expand(choices); }
            finally { CpuProfile.Stop(CpuProfile.Op.Expand, t); }
        }

        private static CpuKnowledge Know(BattleFacade facade, BattleActor actor)
        {
            long t = CpuProfile.Start();
            try { return CpuKnowledge.From(facade.State, actor); }
            finally { CpuProfile.Stop(CpuProfile.Op.Knowledge, t); }
        }

        private int Eval(ActionOutcome outcome, out RatedReason reason)
        {
            long t = CpuProfile.Start();
            try { return _evaluator.Evaluate(outcome, out reason); }
            finally { CpuProfile.Stop(CpuProfile.Op.Evaluate, t); }
        }

        /// <summary>1候補ぶんの枝。点と、その先を伸ばすための局面を持つ。</summary>
        private sealed class Branch
        {
            public BattleActionResult Action { get; }
            public BattleFacade Facade { get; }
            public int Value { get; }
            public RatedReason Reason { get; }
            public bool Finished { get; }

            public Branch(
                BattleActionResult action, BattleFacade facade,
                int value, RatedReason reason, bool finished)
            {
                Action = action;
                Facade = facade;
                Value = value;
                Reason = reason;
                Finished = finished;
            }
        }
    }
}
