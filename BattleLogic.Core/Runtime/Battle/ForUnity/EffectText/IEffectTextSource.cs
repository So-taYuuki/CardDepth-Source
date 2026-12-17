using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Runtime.Battle.ForUnity.EffectText
{
    internal interface IEffectTextSource
    {
        bool TryTemplate(string key, out string template);
    }

    internal sealed class JapaneseEffectTextSource : IEffectTextSource
    {
        private static readonly Dictionary<string, string> Templates = new()
        {
            // --- 効果 ---
            { "hp.damage.opponent",             "相手に{amount}ダメージ" },
            { "hp.damage.self",                 "自分に{amount}ダメージ" },
            { "hp.heal.self",                   "HPを{amount}回復" },
            { "draw.self",                      "{amount}枚ドロー" },
            { "draw.opponent",                  "相手が{amount}枚ドロー" },
            { "discard.self",                   "自分の手札を{amount}枚捨てる" },
            { "discard.opponent",               "相手の手札を{amount}枚捨てる" },
            { "depth.dive",                     "深度を{amount}潜る" },
            { "depth.surface",                  "深度を{amount}浮上する" },
            { "depth.set",                      "深度を{amount}にする" },
            { "depth.choice",                   "上下を選び深度をその方向に{amount}移動する"},
            { "target.set",                     "ターゲットを{amount}にする" },
            { "mark.claim.current",             "今の深度の踏破の印を相手から奪う" },
            { "mark.claim.depth",               "深度{amount}の踏破の印を相手から奪う" },
            { "aeff.grant",                     "{lifetime}、{children}" },
            // 既に場に出ているものの説明。**寿命は入れない**(残りは別に出す)
            { "aeff.active",                    "{children}" },
            { "post.draw.discardcount",         "、その枚数ドロー" },
            { "discard.self.all",                "手札を全て捨てる{children}" },

            // --- 深度ルール（DepthRuleFactBuilder が組む。BattleView.DepthRules に載る）---
            { "depth.rule.target.set",          "ターゲットが{amount}に固定される" },
            { "depth.rule.corrosion",           "ターン終了時に{amount}ダメージを受ける" },
            { "depth.rule.toll",                "ターン終了時に{amount}ダメージを受ける" },
            { "depth.rule.damage.triple",       "与えるダメージが3倍になる" },
            { "depth.rule.damage.double",       "与えるダメージが2倍になる" },
            { "depth.rule.draw.double",         "ドローする枚数が2倍になる" },
            { "depth.rule.formation.all",       "どの演算で出しても全ての追加効果が発火する" },
            { "depth.rule.rider.count",         "成立した演算の数だけ追加効果の回数が増える" },
            { "depth.rule.win.dominion",        "{amount}" },

            // --- amount（効果キーから使い回される）---
            { "amount.literal",                 "{value}" },
            { "amount.handcount",               "手札の枚数ぶん" },
            { "amount.target",                  "ターゲットの数字ぶん" },
            { "amount.targetmul5",              "ターゲットの数字×5" },
            { "amount.fieldstack",              "場の枚数ぶん" },
            { "amount.depth",                   "深度の値ぶん" },
            { "amount.depthtimes",              "深度×{factor}" },
            { "amount.ownmarkstimes",           "自分の踏破の印の数×{factor}" },
            { "amount.markdifference",          "印の差ぶん" },
            { "amount.depthtoll",               "深度に応じた" },
            { "amount.dominion",                "深度{value}の踏破の印を持ったまま{factor}ターン連続で終えると勝利" },

            // --- 条件 ---
            { "cond.depth.bigger",              "深度{value}より上なら" },
            { "cond.fieldtop.odd",              "場のトップが奇数なら" },
            { "cond.fieldtop.even",             "場のトップが偶数なら" },
            { "cond.applied.sum",               "和で出したなら" },
            { "cond.applied.sub",               "差で出したなら" },
            { "cond.applied.mul",               "積で出したなら" },
            { "cond.breakthrough.has",          "深度{value}の踏破の印を持っているなら" },
            { "cond.breakthrough.not",          "深度{value}の踏破の印を相手が持っているなら" },
            { "cond.marks.more",                "印を相手より多く持っているなら" },

            // --- lifetime ---
            { "life.turn.own",                  "自分のターン{value}回の間" },
            { "life.turn.opponent",             "相手のターン{value}回の間" },
            { "life.turn.every",                "{value}ターンの間" },
            { "life.applycount",                "{value}回だけ" },
            { "life.untilendofturn",            "このターンの間" },

            // --- lifetime(残り)。**実体側**にしか無い。定義側の life.* とは別物で、
            //     ActiveEffectFactBuilder.BuildRemaining が組む ---
            { "life.remaining.turn.own",        "自分のターンあと{value}回" },
            { "life.remaining.turn.opponent",   "相手のターンあと{value}回" },
            { "life.remaining.turn.every",      "あと{value}ターン" },
            { "life.remaining.applycount",      "あと{value}回" },
            { "life.remaining.untilendofturn",  "このターンの終わりまで" },

            // --- ActiveEffect条件 ---
            { "aeff.cond.damage.cardonly",      "カードのダメージとき" },
            { "aeff.cond.target.opponent",      "対象が使用者の相手のとき" },
            { "aeff.cond.target.owner",         "対象が使用者のとき" },
            { "aeff.cond.turn.opponent",        "ターンが使用者の相手のとき" },
            { "aeff.cond.depth.equals",         "深度が同一のとき" },

            // --- ActiveEffect の振る舞い（Modifier / Reaction / Filter）---
            { "mod.damage.add",                 "ダメージ+{amount}" },
            { "mod.damage.cap",                 "与えるダメージは最大{amount}" },
            { "mod.damage.double",              "与えるダメージ2倍" },
            { "mod.damage.nullify",             "ダメージを受けない" },
            { "mod.target.reverse",             "ダメージの対象を入れ替える" },
            { "mod.target.replace",             "ターゲットを{amount}に置き換える" },
            { "mod.destination.deckbottom",     "出したカードは山札の一番下へ" },
            { "mod.mark.protect.claim",         "踏破の印を効果で奪われない" },
            { "react.damage.share",             "受けたダメージを相手にも与える（自分は追加で{amount}ダメージ）" },
            { "react.damage.reflect",           "受けたダメージを{amount}まで相手に返す" },
            { "react.damage.healconvert",       "受けるはずだったダメージぶん回復する" },
            { "filter.locknumber",              "数字{amount}のカードしか出せない" },

            // --- Destination の種類　---
            { "dest.deckbottom",                "このカードは場に置かれず山札の一番下に戻る" },
            { "dest.fieldbottom",               "このカードは場に置かれず場の一番下に戻る" },

            // --- ActiveEffect の表示名 ---
            // ここだけ**キーの出どころが違う**。上の帯は EffectFactBuilder が組むキー(ドット区切り)だが、
            // 下の9件は `ActiveEffectDefinition.name` をそのまま引く。カタログで name を変えたらここも変える。
            // 引くのは BattleViewFactory(→ ActiveEffectStatusView.DisplayName)。
            // 名前は効果1件ぶんの短い名札で、数値は入れない(View が amount を持っていないため)。
            { "DamageShare",                    "ダメージ共有" },
            { "HealConvert",                    "ダメージを回復に変換" },
            { "DotDamage",                      "継続ダメージ" },
            { "DamageTakenUp",                  "相手の被ダメージ増加" },
            { "DamageReflection",               "ダメージ反射" },
            { "DoubleDamageModifier",           "被ダメージ2倍" },
            { "LockFieldNumber",                "場のトップ凍結" },
            { "DepthSetBind",                   "数字の縛り" },
            { "MProtect",                       "印守り" },
        };

        public bool TryTemplate(string key, out string template)
            => Templates.TryGetValue(key, out template);
    }
}
