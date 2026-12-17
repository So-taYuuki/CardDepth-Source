using System;
using System.Collections.Generic;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 名前から CPU を作る。対戦を回すとき「誰と誰を戦わせるか」を文字列で指定できるように。
    /// 追加するときはここ1箇所。
    /// </summary>
    internal static class CpuCatalog
    {
        public static IReadOnlyList<string> Names => new[]
        {
            "simple", "lookahead", "weak", "strong", "deep", "viewdeep",
            "search2", "search3", "search5", "pimc3", "pimc5",
            "deep6", "pimc3d6", "pimc5d6"
        };

        public static ICpuActionSelector Create(string name, bool explain = false)
        {
            switch (name)
            {
                case "simple":
                    return new SimpleCpuActionSelector();

                case "lookahead":
                    return Lookahead(CpuWeights.Default(), explain, "lookahead");

                case "weak":
                    return Lookahead(CpuWeights.Weak(), explain, "weak");

                case "strong":
                    return Lookahead(CpuWeights.Strong(), explain, "strong");

                case "deep":
                    return Lookahead(CpuWeights.Deep(), explain, "deep");

                // ⚠ **2026-09-02 以降 "deep" と完全に同じもの。**
                // もとは「reader を挿さない deep」= BattleView だけで戦わせる比較用だったが、
                // reader(IDeepStateReader / ReflectionStateReader)を撤去したので差が無い。
                // 名前を残してあるのは CLAUDE.md の CPU 一覧と過去の実測ログが参照しているため。
                // **新しい比較には使わないこと**(同じものを2回回すだけになる)。
                case "viewdeep":
                    return Lookahead(CpuWeights.Deep(), explain, "viewdeep");

                // 数手読み。重みは deep と同じにしてある = **差分がそのまま読みの深さの効果**。
                // 相手の手番をシミュレートする都合で相手の手札を覗いてしまうので、
                // determinization が入るまでは「上限の測定用」であって出荷対象ではない。
                //
                // 実測(vs viewdeep / 300戦・パリティ 47.7%):
                //   turns=2 → 46.7%(差なし) / 3 → 29.0% / 4 → 26.7% / 5 → 15.7% / 6 → 13.0% / 7 → 8.7%
                // **偶数ターン(相手の手番で終わる線)を足しても伸びない。**
                // 伸びるのは自分の手番を1つ足したときだけ。
                case "search2":
                    return Search(CpuWeights.Deep(), turns: 2, explain: explain, name: "search2");

                case "search3":
                    return Search(CpuWeights.Deep(), turns: 3, explain: explain, name: "search3");

                case "search5":
                    return Search(CpuWeights.Deep(), turns: 5, explain: explain, name: "search5");

                // determinization 入り。**相手の手札も山札の並びも見ない**ので、
                // 情報ポリシーを満たしていて出荷できる。
                // 同じ turns の search* との差が「相手手札を覗けないことの代償」。
                case "pimc3":
                    return Search(CpuWeights.Deep(), turns: 3, explain: explain,
                        name: "pimc3", samples: 8, determinize: true);

                case "pimc5":
                    return Search(CpuWeights.Deep(), turns: 5, explain: explain,
                        name: "pimc5", samples: 8, determinize: true);

                // 深度6版(支配の勝ち)向け。重みは Deep6() = Deep + 支配の項。
                // **deep / pimc3 / pimc5 は深度4版のまま残す**(過去の実測と比べられるように)。
                case "deep6":
                    return Lookahead(CpuWeights.Deep6(), explain, "deep6");

                case "pimc3d6":
                    return Search(CpuWeights.Deep6(), turns: 3, explain: explain,
                        name: "pimc3d6", samples: 8, determinize: true);

                case "pimc5d6":
                    return Search(CpuWeights.Deep6(), turns: 5, explain: explain,
                        name: "pimc5d6", samples: 8, determinize: true);

                case "deep-hand":
                case "deep-skill":
                case "deep-effect":
                case "deep-depth":
                case "deep-deck":
                    return Lookahead(
                        CpuWeights.DeepOnly(name.Substring("deep-".Length)), explain, name);

                default:
                    // "search:turns=4,beam=16" 形式。読みの形だけ振るための口。
                    // プリセットを増やさずに深さと beam の掃引を対戦で回せるようにする。
                    if (name != null && name.StartsWith(SearchPrefix))
                    {
                        ParseSearch(name.Substring(SearchPrefix.Length),
                            out var t, out var b, out var n, out var inTurn, out var opp, out var sort, out var w);
                        // samples を指定した = 平均を取る気がある = 決定化する意図。
                        return Search(w, t, explain, name, b,
                            samples: n, determinize: n > 1, inTurnLeafCap: inTurn,
                            opponentModel: opp, sortDeepNodes: sort != 0);
                    }

                    // "tune:DamageDealt=10,DepthBias=6" 形式。deep を土台に重みだけ差し替える。
                    // 重み探索を対戦で回すための口で、プリセットを増やさずに済ませる。
                    if (name != null && name.StartsWith(TunePrefix))
                    {
                        return Lookahead(
                            ParseTuned(name.Substring(TunePrefix.Length)), explain, name);
                    }
                    throw new ArgumentException(
                        $"未知の CPU 名: {name} (使えるのは {string.Join(", ", Names)} / {TunePrefix}Key=Value,...)");
            }
        }

        public const string TunePrefix = "tune:";
        public const string SearchPrefix = "search:";

        /// <summary>
        /// "turns=4,beam=16,samples=8" を読む。既定は turns=3 / beam=8 / samples=1。
        /// **samples を 2 以上にすると決定化が入る**(= カンニングをやめる)。
        /// inturn=N は試験用: 自分のターン内を全部読み、手順が N を超えたら貪欲に戻す(既定 0 = 貪欲)。
        /// opp=1 は試験用: 相手の手番を自分の根(turns=1)と同じ形で読む(既定 0 = その場の1手読み)。
        /// sort=1 は試験用: 根より深い自分の手番も根と同じく全候補に点を付けて上位 beam 件を伸ばす(既定 0 = 展開順の先頭 beam 件)。
        /// 未知のキーは黙って捨てず例外にする(タイプミスに気づかず測ると測定が無駄になる)。
        /// </summary>
        private static void ParseSearch(
            string spec, out int turns, out int beam, out int samples, out int inTurn,
            out int opponentModel, out int sortDeepNodes, out CpuWeights weights)
        {
            turns = 3;
            beam = 8;
            samples = 1;
            inTurn = 0;
            opponentModel = 0;
            sortDeepNodes = 0;
            // 読みの形だけでなく**重みも同じ指定で振れる**ようにしてある。
            // "search:turns=3,samples=8,OpponentOptions=32" のように書ける。
            // 1手読み(tune:)では測れない項目 —— 複数手先を前提にする評価 —— を
            // 対戦で検証するのに要る。土台は tune: と同じ Deep()。
            weights = CpuWeights.Deep();
            if (string.IsNullOrWhiteSpace(spec)) { return; }

            foreach (var pair in spec.Split(','))
            {
                if (pair.Length == 0) { continue; }

                var parts = pair.Split('=');
                if (parts.Length != 2)
                {
                    throw new ArgumentException($"探索の指定が Key=Value になっていない: {pair}");
                }
                if (!int.TryParse(parts[1].Trim(), out var value))
                {
                    throw new ArgumentException($"探索の値が整数でない: {pair}");
                }

                var key = parts[0].Trim();
                switch (key)
                {
                    case "turns": turns = value; break;
                    case "beam": beam = value; break;
                    case "samples": samples = value; break;
                    case "inturn": inTurn = value; break;
                    case "opp": opponentModel = value; break;
                    case "sort": sortDeepNodes = value; break;
                    default:
                        // 読みの形でなければ重み名として解釈する。
                        // ここも**未知のキーは黙って捨てず例外**(タイプミスで測定が無駄になる)。
                        var property = typeof(CpuWeights).GetProperty(key);
                        if (property == null || property.PropertyType != typeof(int))
                        {
                            throw new ArgumentException(
                                $"未知の探索パラメータ / 重み: {key}");
                        }
                        property.SetValue(weights, value);
                        break;
                }
            }
        }

        /// <summary>
        /// "Key=Value,Key=Value" を Deep() の上に載せる。
        /// 未知のキーは黙って捨てず例外にする(タイプミスに気づかず測ると測定が無駄になる)。
        /// </summary>
        private static CpuWeights ParseTuned(string spec)
        {
            var weights = CpuWeights.Deep();
            if (string.IsNullOrWhiteSpace(spec)) { return weights; }

            var type = typeof(CpuWeights);
            foreach (var pair in spec.Split(','))
            {
                if (pair.Length == 0) { continue; }

                var parts = pair.Split('=');
                if (parts.Length != 2)
                {
                    throw new ArgumentException($"重みの指定が Key=Value になっていない: {pair}");
                }

                var property = type.GetProperty(parts[0].Trim());
                if (property == null || property.PropertyType != typeof(int))
                {
                    throw new ArgumentException($"未知の重み: {parts[0]}");
                }
                if (!int.TryParse(parts[1].Trim(), out var value))
                {
                    throw new ArgumentException($"重みの値が整数でない: {pair}");
                }
                property.SetValue(weights, value);
            }
            return weights;
        }

        private static ICpuActionSelector Search(
            CpuWeights weights, int turns, bool explain, string name,
            int beam = 8, int samples = 1, bool determinize = false, int inTurnLeafCap = 0,
            int opponentModel = 0, bool sortDeepNodes = false)
        {
            weights.Explain = explain;
            return new SearchCpuActionSelector(
                new WeightedEvaluator(weights),
                turns,
                beam,
                new ActionExpander(),
                new SimpleCpuActionSelector(),
                name,
                samples,
                determinize,
                inTurnLeafCap,
                opponentModel,
                sortDeepNodes);
        }

        private static ICpuActionSelector Lookahead(
            CpuWeights weights, bool explain, string name)
        {
            weights.Explain = explain;
            return new LookaheadCpuActionSelector(
                new WeightedEvaluator(weights),
                new ActionExpander(),
                new SimpleCpuActionSelector(),
                name);
        }
    }
}
