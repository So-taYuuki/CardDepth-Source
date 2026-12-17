using System;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Battle.ForUnity.Factory.CardFactory;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using BattleLogic.Core.Runtime.Cards.Effects.ActiveEffect.EffectLifetimeInstance;
using BattleLogic.Core.Runtime.Battle.ForUnity.EffectText;

namespace BattleLogic_sandbox.Check
{
    /// <summary>
    /// 効果テキストの健全性チェック3本。異常が1件でもあれば戻り値が 1 になる。
    ///   ① キー漏れ   : Builder が出したキーがテーブルに登録されているか
    ///   ② 穴残り     : 描画結果に埋まらなかった {...} や [[key]] が残っていないか
    ///   ③ 取りこぼし : 子/数量/寿命を持つのにテンプレートに穴が無く、黙って消えていないか
    /// ②と③は逆向きの対。片方だけだと「静かに欠ける」バグが通り抜ける。
    /// </summary>
    internal static class EffectTextCheck
    {
        public static int Run(System.IO.TextWriter output)
        {
            var builder = new EffectFactBuilder();
            var source = new JapaneseEffectTextSource();
            var describer = new EffectDescriber(source);

            var cards = new List<CardDefinition>();
            cards.AddRange(DepthCardCatalog.CreateAll());
            cards.AddRange(FireCardCatalog.CreateAll());
            cards.AddRange(IceCardCatalog.CreateAll());

            // ① キー漏れ
            var keys = cards
                .SelectMany(builder.BuildCard)
                .SelectMany(EffectFactBuilder.AllKeys)
                .Distinct()
                .OrderBy(k => k)
                .ToList();
            var unknown = keys.Where(k => k.StartsWith("unknown.")).ToList();
            var missing = keys.Where(k => !source.TryTemplate(k, out _)).ToList();

            // ② 穴残り
            var holes = new List<string>();
            foreach (var card in cards)
            {
                var text = describer.DescribeCard(builder.BuildCard(card));
                if (text.Contains("{") || text.Contains("}") || text.Contains("[["))
                {
                    holes.Add(card.CardName + " : " + text.Replace("\n", " / "));
                }
            }

            // ③ 取りこぼし
            var dropped = new SortedSet<string>();
            foreach (var fact in cards.SelectMany(builder.BuildCard))
            {
                FindDropped(fact, source, dropped);
            }

            // ④ 継続効果の名札
            // ①〜③は Builder が組むキーだけを見るので、`ActiveEffectDefinition.name` は通らない。
            // これは BattleViewFactory が別経路で引くキーなので、登録漏れを別に数える。
            var effectNames = cards
                .SelectMany(c => c.BaseEffects.Concat(c.RiderEffects))
                .OfType<AddActiveEffectDefinition>()
                .Select(e => e.ActiveEffectDefinition.name)
                .Distinct()
                .OrderBy(n => n)
                .ToList();
            var missingNames = effectNames
                .Where(n => !source.TryTemplate(n, out _))
                .ToList();

            // ⑤ 深度ルール
            // ルールは EffectFactBuilder ではなく DepthRuleFactBuilder が組むので、①〜③を素通りする。
            // BattleView.DepthRules に載る文字列なので、ここで穴とキー漏れの両方を見る。
            var factory = new DepthRuleSetsFactory();
            var depthRuleSets = new[]
            {
                (Name: "001", Rules: factory.CreateDepthRuleSets001().DepthRules),
                (Name: "001Depth3", Rules: factory.CreateDepthRuleSets001Depth3().DepthRules),
                (Name: "002", Rules: factory.CreateDepthRuleSets002().DepthRules),
            };
            var depthRules = depthRuleSets.SelectMany(s => s.Rules).ToList();
            var ruleFacts = depthRules.Select(DepthRuleFactBuilder.Build).ToList();
            var ruleKeys = ruleFacts
                .SelectMany(EffectFactBuilder.AllKeys)
                .Distinct()
                .OrderBy(k => k)
                .ToList();
            var ruleMissing = ruleKeys
                .Where(k => k.StartsWith("unknown.") || !source.TryTemplate(k, out _))
                .ToList();
            var ruleHoles = new List<string>();
            for (int i = 0; i < depthRules.Count; i++)
            {
                var text = describer.Describe(ruleFacts[i]);
                if (text.Contains("{") || text.Contains("}") || text.Contains("[["))
                {
                    ruleHoles.Add($"深度{depthRules[i].RequiredDepth.Value} : {text}");
                }
            }

            // ⑥ 継続効果の中身と残り(BattleView.ActiveEffects に載る2本)
            // aeff.active は付与側(aeff.grant)と別のキーなので①〜③を素通りする。
            // 残りは**実体側の寿命の型**からしか組めないので、5種を直接組んで見る。
            var appliedDefinitions = cards
                .SelectMany(c => c.BaseEffects.Concat(c.RiderEffects))
                .OfType<AddActiveEffectDefinition>()
                .Select(e => e.ActiveEffectDefinition)
                .Where(d => d != null)
                .Distinct()
                .ToList();
            var appliedFacts = appliedDefinitions
                .Select(d => ActiveEffectFactBuilder.BuildApplied(d, builder))
                .ToList();
            var appliedMissing = appliedFacts
                .SelectMany(EffectFactBuilder.AllKeys)
                .Distinct()
                .Where(k => k.StartsWith("unknown.") || !source.TryTemplate(k, out _))
                .OrderBy(k => k)
                .ToList();
            var appliedHoles = new List<string>();
            for (int i = 0; i < appliedFacts.Count; i++)
            {
                var text = describer.Describe(appliedFacts[i]);
                if (text.Contains("{") || text.Contains("}") || text.Contains("[["))
                {
                    appliedHoles.Add($"{appliedDefinitions[i].name} : {text}");
                }
            }

            var remainings = new ActiveEffectLifetime[]
            {
                new OwnTurnLifetime(2),
                new OpponentTurnLifetime(2),
                new EveryTurnLifetime(2),
                new ApplyCountLifetime(2),
                new UntilEndOfTurnLifetime(),
            };
            var remainingHoles = new List<string>();
            foreach (var lifetime in remainings)
            {
                var text = describer.DescribeLifetime(
                    ActiveEffectFactBuilder.BuildRemaining(lifetime));
                if (text.Length == 0 || text.Contains("{") || text.Contains("}") || text.Contains("[["))
                {
                    remainingHoles.Add($"{lifetime.GetType().Name} : {text}");
                }
            }

            output.WriteLine($"cards={cards.Count} keys={keys.Count} aeffNames={effectNames.Count}"
                + $" depthRules={depthRules.Count} aeffApplied={appliedDefinitions.Count}");
            Report(output, "① Builder が型を知らない", unknown);
            Report(output, "① テーブルに登録が無い", missing);
            Report(output, "② 穴残り/引けないキー", holes.Distinct().ToList());
            Report(output, "③ 黙って消えている", dropped.ToList());
            Report(output, "④ 継続効果の名札が引けない", missingNames);
            Report(output, "⑤ 深度ルールのキーが引けない", ruleMissing);
            Report(output, "⑤ 深度ルールに穴が残る", ruleHoles);
            Report(output, "⑥ 継続効果の中身のキーが引けない", appliedMissing);
            Report(output, "⑥ 継続効果の中身に穴が残る", appliedHoles);
            Report(output, "⑥ 継続効果の残りが出せない", remainingHoles);

            // 深度ルールは数件なので全文を出す。**目で読めることがこの機能の目的**なので、
            // 検査が緑でも文面がおかしければここで気づける。
            output.WriteLine("  深度ルールの文面:");
            int ruleOffset = 0;
            foreach (var set in depthRuleSets)
            {
                output.WriteLine($"    [{set.Name}]");
                for (int i = 0; i < set.Rules.Count; i++)
                {
                    output.WriteLine(
                        $"      深度{set.Rules[i].RequiredDepth.Value} : {describer.Describe(ruleFacts[ruleOffset + i])}");
                }
                ruleOffset += set.Rules.Count;
            }

            // 継続効果も全文を出す。目で読めることが目的なのは深度ルールと同じ。
            // **同じ内容が何枚ものカードに乗っている**(定義は参照が別)ので、文面で畳む。
            output.WriteLine("  継続効果の文面:");
            var appliedLines = new SortedSet<string>();
            for (int i = 0; i < appliedFacts.Count; i++)
            {
                appliedLines.Add(
                    $"    {appliedDefinitions[i].name} : {describer.Describe(appliedFacts[i])}");
            }
            foreach (var line in appliedLines) { output.WriteLine(line); }

            // 残りの文面も5種そのまま出す。単位が付いているかは目で見ないと分からない。
            output.WriteLine("  継続効果の残りの文面(残り2で組んだ場合):");
            foreach (var lifetime in remainings)
            {
                output.WriteLine($"    {lifetime.GetType().Name} : "
                    + describer.DescribeLifetime(ActiveEffectFactBuilder.BuildRemaining(lifetime)));
            }

            return unknown.Count + missing.Count + holes.Count + dropped.Count
                + missingNames.Count + ruleMissing.Count + ruleHoles.Count
                + appliedMissing.Count + appliedHoles.Count + remainingHoles.Count == 0 ? 0 : 1;
        }

        private static void FindDropped(
            EffectFact fact, IEffectTextSource source, ISet<string> found)
        {
            source.TryTemplate(fact.Key, out var template);
            template ??= "";

            if (fact.Children.Count > 0 && !template.Contains("{children}"))
            {
                found.Add($"{fact.Key} : Children {fact.Children.Count}件が消える (\"{template}\")");
            }
            if (fact.Amount != null && !template.Contains("{amount}"))
            {
                found.Add($"{fact.Key} : Amount が消える (\"{template}\")");
            }
            if (fact.Lifetime.Count > 0 && !template.Contains("{lifetime}"))
            {
                found.Add($"{fact.Key} : Lifetime が消える (\"{template}\")");
            }

            foreach (var child in fact.Children) { FindDropped(child, source, found); }
        }

        private static void Report(
            System.IO.TextWriter output, string label, IReadOnlyList<string> items)
        {
            output.WriteLine($"{label} : {items.Count}");
            foreach (var item in items) { output.WriteLine("   ! " + item); }
        }

        /// <summary>全カードの説明文を目視用に出す。</summary>
        public static void Dump(System.IO.TextWriter output)
        {
            var builder = new EffectFactBuilder();
            var describer = new EffectDescriber(new JapaneseEffectTextSource());

            var cards = new List<CardDefinition>();
            cards.AddRange(DepthCardCatalog.CreateAll());
            cards.AddRange(FireCardCatalog.CreateAll());
            cards.AddRange(IceCardCatalog.CreateAll());

            foreach (var group in cards.GroupBy(c => c.CardName).OrderBy(g => g.Key))
            {
                output.WriteLine("-- " + group.Key);
                var text = describer.DescribeCard(builder.BuildCard(group.First()));
                foreach (var line in text.Split('\n')) { output.WriteLine("     " + line); }
            }
        }
    }
}