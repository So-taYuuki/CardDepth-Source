using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 重み付き線形評価。材料は CpuKnowledge が通したものだけ。
    ///
    /// **引いたカードの中身を見ない**のがこの実装の肝。
    /// 1手読みは候補ごとに実際に効果を解決してしまうので、素朴に行動後の手札を評価すると
    /// 「Aを出すと3を引く / Bを出すと5を引く」まで見えてしまう(=山札の覗き見)。
    /// そこで行動前に手札にあった Id の集合と突き合わせ、
    ///   ・残った既知カード → 中身を見て評価してよい
    ///   ・新しく増えたカード → **枚数としてだけ**数える
    /// に分ける。これで山札の情報は評価に一切入らない。
    /// </summary>
    internal sealed class WeightedEvaluator : IActionEvaluator
    {
        private readonly CpuWeights _weights;

        public WeightedEvaluator(CpuWeights weights)
        {
            _weights = weights;
        }

        public CpuWeights Weights => _weights;

        public int Evaluate(ActionOutcome outcome, out RatedReason reason)
        {
            var before = outcome.Before;
            var after = outcome.After;
            var notes = _weights.Explain ? new List<string>() : null;

            // ---- 決着は他の全項目を押し切る ----
            if (outcome.Finished)
            {
                bool iWon =
                    (before.Me == BattleActor.Player && outcome.Result == BattleResultType.PlayerWin) ||
                    (before.Me == BattleActor.Enemy && outcome.Result == BattleResultType.EnemyWin);
                bool iLost =
                    (before.Me == BattleActor.Player && outcome.Result == BattleResultType.EnemyWin) ||
                    (before.Me == BattleActor.Enemy && outcome.Result == BattleResultType.PlayerWin);

                if (iWon)
                {
                    notes?.Add($"勝ち +{_weights.Win}");
                    reason = Wrap(notes);
                    return _weights.Win;
                }
                if (iLost)
                {
                    notes?.Add($"負け -{_weights.Lose}");
                    reason = Wrap(notes);
                    return -_weights.Lose;
                }
                // 引き分けはここに来る。以下の通常評価に落とす。
                notes?.Add("引き分け決着");
            }

            int score = 0;

            // ---- HP の増減 ----
            int dealt = before.OpponentHp - after.OpponentHp;
            if (dealt > 0)
            {
                score += dealt * _weights.DamageDealt;
                notes?.Add($"与ダメ {dealt} → +{dealt * _weights.DamageDealt}");
            }

            int selfDelta = after.SelfHp - before.SelfHp;
            if (selfDelta < 0)
            {
                score += selfDelta * _weights.SelfDamage; // selfDelta は負
                notes?.Add($"被ダメ {-selfDelta} → {selfDelta * _weights.SelfDamage}");
            }
            else if (selfDelta > 0)
            {
                score += selfDelta * _weights.SelfHeal;
                notes?.Add($"回復 {selfDelta} → +{selfDelta * _weights.SelfHeal}");
            }

            // ---- 手札(既知分と新規分を分けて数える) ----
            var knownIds = new HashSet<int>(before.SelfHand.Select(c => c.Id.Value));
            var retained = after.SelfHand
                .Where(c => knownIds.Contains(c.Id.Value))
                .ToList();
            int gained = after.SelfHandCount - retained.Count;

            score += retained.Count * _weights.HandKeep;
            if (retained.Count != 0 && _weights.HandKeep != 0)
            {
                notes?.Add($"残り手札 {retained.Count} → +{retained.Count * _weights.HandKeep}");
            }

            if (gained > 0)
            {
                score += gained * _weights.DrawValue;
                notes?.Add($"ドロー {gained}枚(中身は見ない) → +{gained * _weights.DrawValue}");
            }

            int variety = retained.Select(c => c.CardNumber).Distinct().Count();
            score += variety * _weights.HandVariety;
            if (variety != 0 && _weights.HandVariety != 0)
            {
                notes?.Add($"既知手札の数字 {variety}種 → +{variety * _weights.HandVariety}");
            }

            // ---- 深度 ----
            // 深いほどダメージが増幅される(深度4で2倍)。有利なら踏み込み、不利なら浅く。
            int lead = after.SelfHp - after.OpponentHp;
            if (lead != 0 && _weights.DepthBias != 0)
            {
                int sign = lead > 0 ? 1 : -1;
                int depthTerm = sign * (after.Depth - 1) * _weights.DepthBias;
                score += depthTerm;
                notes?.Add($"深度 {after.Depth} / HP差 {lead} → {(depthTerm >= 0 ? "+" : "")}{depthTerm}");
            }

            score += Deep(after, retained, notes);

            reason = Wrap(notes);
            return score;
        }

        /// <summary>
        /// もともと「BattleView に載っていない材料」だった項。
        ///
        /// **2026-08-23: 全部 BattleView 経由で取れるようになった。**
        /// 手札の実質値は効果テキストの IR から、スキルCD / 山札 / 深度到達 /
        /// ActiveEffect の残り寿命は BattleView 拡張から読む。
        /// 仮設だった読み取り役は 2026-09-02 に撤去済みで、材料の経路は
        /// **CpuKnowledge の1本だけ**。
        /// </summary>
        private int Deep(
            CpuKnowledge after, IReadOnlyList<CardView> retained, List<string> notes)
        {
            int score = 0;

            // ---- 手札に残ったカードの実質値(IR から見積もる) ----
            //
            // **見るのは retained(行動前から持っていたカード)だけ。**
            // 2026-08-24 修正: ここは after.SelfHandPotential() = 行動後の手札全部を見ていて、
            // **この行動で引いたカードの中身まで評価に入っていた** = 山札の覗き見。
            // 上の HandKeep / DrawValue / HandVariety には既知/新規の切り分けがあったのに、
            // 後から足したこの項だけ素通しになっていた。
            // `--policy-check` が「隠された並びを変えると deep の手が変わる」として検出した。
            if (_weights.HandPotential != 0 || _weights.DeadCardPenalty != 0)
            {
                int potential = 0;
                int dead = 0;
                foreach (var known in retained)
                {
                    var card = CardPotentialEstimator.Of(known);
                    if (card.AmountIsDynamic) { continue; }
                    potential += card.NetValue;
                    if (card.NetValue < 0) { dead++; }
                }
                score += potential * _weights.HandPotential;
                score -= dead * _weights.DeadCardPenalty;
                if (potential != 0 || dead != 0)
                {
                    notes?.Add($"手札の実質値 {potential} / 腐り札 {dead}枚 → "
                             + $"{potential * _weights.HandPotential - dead * _weights.DeadCardPenalty}");
                }
            }

            // ---- スキル ----
            if (after.SelfSkillUsable && _weights.SkillReady != 0)
            {
                score += _weights.SkillReady;
                notes?.Add($"自スキル使用可 → +{_weights.SkillReady}");
            }
            if (after.OpponentSkillCooldown > 0 && _weights.OpponentSkillLocked != 0)
            {
                int term = after.OpponentSkillCooldown * _weights.OpponentSkillLocked;
                score += term;
                notes?.Add($"敵スキルCD {after.OpponentSkillCooldown} → +{term}");
            }

            // ---- 未到達の深度(初到達2ドローが眠っている) ----
            if (_weights.UnreachedDepth != 0)
            {
                int unreached = 0;
                for (int d = 1; d < after.DepthReached.Count; d++)
                {
                    if (!after.DepthReached[d]) { unreached++; }
                }
                if (unreached != 0)
                {
                    score += unreached * _weights.UnreachedDepth;
                    notes?.Add($"未到達深度 {unreached} → +{unreached * _weights.UnreachedDepth}");
                }
            }

            // ---- 踏破の印(奪い合う通貨) ----
            // **深度ごとに価値が違う**。深度ルールがどの印を鍵にしているかで、同じ印が
            // 資産にも負債にもなる(実測: 税が深度3の印・倍化が深度4の印を見ていたとき、
            // 深度3の印の最終保持者の勝率は 38.2% = 純粋な負債だった)。
            // だから一律の重みでは表せない。符号も深度ごとに振れるようにしてある。
            //
            // 合計 = Σ_深度 (自分の印 - 相手の印) × (DepthBreakThrough + その深度の重み)
            //   DepthBreakThrough      … 全深度に等しく効く土台
            //   DepthBreakThrough2/3/4 … その深度にだけ足す差分(深度5以降は差分なし = 土台だけ)
            if (_weights.DepthBreakThrough != 0
                || _weights.DepthBreakThrough2 != 0
                || _weights.DepthBreakThrough3 != 0
                || _weights.DepthBreakThrough4 != 0
                || _weights.DepthBreakThrough5 != 0
                || _weights.DepthBreakThrough6 != 0)
            {
                int total = 0;
                string detail = "";
                for (int d = 2; d < after.SelfDepthBreakThrough.Count; d++)
                {
                    int weight = _weights.DepthBreakThrough + _weights.PerDepthBreakThrough(d);
                    if (weight == 0) { continue; }

                    int self = d < after.SelfDepthBreakThrough.Count
                        && after.SelfDepthBreakThrough[d] ? 1 : 0;
                    int opponent = d < after.OpponentDepthBreakThrough.Count
                        && after.OpponentDepthBreakThrough[d] ? 1 : 0;
                    int diff = self - opponent;
                    if (diff == 0) { continue; }

                    total += diff * weight;
                    detail += $" d{d}:{diff:+#;-#;0}";
                }
                if (total != 0)
                {
                    score += total;
                    notes?.Add($"踏破の印{detail} → {total}");
                }
            }

            // ---- 支配の勝ち(深度6版) ----
            // 材料は深度と印だけ = 上の踏破の印と同じく見てよい情報。
            // 支配の数そのものは BattleView に無いので見ない(進んだかどうかは局面から分かる)。
            // 印の配列が深度6まで無いエンカウント(深度4版)では項ごと 0 になる。
            if (_weights.DominionSelf != 0 || _weights.DominionOpponent != 0)
            {
                int term = 0;
                if (after.Depth >= DominionCountDepth)
                {
                    if (HasMark(after.SelfDepthBreakThrough, DominionMarkDepth))
                    {
                        term += _weights.DominionSelf;
                    }
                    if (HasMark(after.OpponentDepthBreakThrough, DominionMarkDepth))
                    {
                        term -= _weights.DominionOpponent;
                    }
                }
                if (term != 0)
                {
                    score += term;
                    notes?.Add($"支配(深度{after.Depth}) → {(term >= 0 ? "+" : "")}{term}");
                }
            }

            // ---- 山札の薄さ ----
            if (_weights.DeckThin != 0 && after.DeckCount < 15)
            {
                int term = (15 - after.DeckCount) * _weights.DeckThin;
                score -= term;
                notes?.Add($"山札残り {after.DeckCount} → -{term}");
            }

            // ---- 継続効果の残り寿命 ----
            if (_weights.SelfEffectLifetime != 0)
            {
                int mine = after.SelfEffectLifetimeTotal;
                if (mine != 0)
                {
                    score += mine * _weights.SelfEffectLifetime;
                    notes?.Add($"自継続効果 残り計{mine} → +{mine * _weights.SelfEffectLifetime}");
                }
            }
            if (_weights.OpponentEffectLifetime != 0)
            {
                int theirs = after.OpponentEffectLifetimeTotal;
                if (theirs != 0)
                {
                    score -= theirs * _weights.OpponentEffectLifetime;
                    notes?.Add($"敵継続効果 残り計{theirs} → -{theirs * _weights.OpponentEffectLifetime}");
                }
            }

            // ---- 相手に残す選択肢の広さ ----
            // 出した札の値がそのまま次の場のトップになる。場のトップが変われば
            // **相手が出せる値の種類数**が変わる(実測で 1〜4 種と振れる)。
            // 低い幅を残す = 相手を締める、という手をここで初めて評価する。
            if (_weights.OpponentOptions != 0)
            {
                int width = PlayableValueCount(after.FieldTopNumber, after.Target);
                int term = width * _weights.OpponentOptions;
                score -= term;
                notes?.Add($"相手に残す幅 {width}種(場のトップ{after.FieldTopNumber}) → -{term}");
            }

            return score;
        }

        /// <summary>
        /// 場のトップ <paramref name="fieldTop"/> / ターゲット <paramref name="target"/> のとき、
        /// **0〜5 のどの値が出せるか**の種類数。
        ///
        /// **情報ポリシー上、これは見てよい。**使っているのは公開されたルールと
        /// 場のトップ・ターゲットだけで、**相手の手札も山札も一切見ていない**。
        /// 人間もルールを知っていれば同じ数を数えられる(むしろ数えてほしい軸)。
        ///
        /// ⚠ **成立判定の正本は BattleLogic.Core/Runtime/CardUse/Establishment.cs。**
        ///    向こうの式を変えたらここも変える。ズレると評価だけが古いルールで走る。
        /// </summary>
        private static int PlayableValueCount(int fieldTop, int target)
        {
            const int minCardNumber = 0;
            const int maxCardNumber = 5;

            int count = 0;
            for (int value = minCardNumber; value <= maxCardNumber; value++)
            {
                if ((fieldTop + value) % 5 == target
                    || Math.Abs(fieldTop - value) == target
                    || (fieldTop * value) % 5 == target)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 支配を数え始める深度と、鍵になる印の深度。
        ///
        /// ⚠ **正本は DepthRuleSetsFactory.CreateDepthRuleSets002 の AddDominitionWin。**
        ///    向こうの値を変えたらここも変える(PlayableValueCount と同じ扱い)。
        /// </summary>
        private const int DominionCountDepth = 5;
        private const int DominionMarkDepth = 6;

        private static bool HasMark(IReadOnlyList<bool> marks, int depth)
            => depth < marks.Count && marks[depth];

        private static RatedReason Wrap(List<string> notes)
            => new RatedReason(notes ?? new List<string>());
    }
}
