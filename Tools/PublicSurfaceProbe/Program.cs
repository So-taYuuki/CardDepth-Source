// Unity(= IVT を持たない外部アセンブリ)から公開面だけで戦闘が回るかの検証。
// sandbox は InternalsVisibleTo を持つので、この確認は sandbox ではできない。
using System;
using System.Collections.Generic;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Event;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.CPU;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        // (a) 生成口
        var facade = new BattleFacadeFactory().Create(
            new BattleStartRequest("debug_001", "debug_skill001",
                (ulong)(args.Length > 0 ? int.Parse(args[0]) : 1111)));

        // CPU 公開口
        var enemy = CpuAgent.CreateDefault();
        Console.WriteLine($"CpuAgent: {enemy.Name} / 名前一覧 {CpuAgent.Names.Count} 件");

        int handBuilt = 0, discardSeen = 0, depthSeen = 0, eventsSeen = 0, activeEffectsSeen = 0;

        // (b) 表示用の面。**テーブル(IEffectTextSource)は internal のまま**なので、
        //     ここで [[key]] が出たら UI 側では直せない。読めることまで確かめる。
        var textHoles = new List<string>();
        var openingView = facade.CreateView();
        Console.WriteLine($"DepthRules {openingView.DepthRules.Count} 件");
        foreach (var rule in openingView.DepthRules)
        {
            Console.WriteLine($"  深度{rule.RequiredDepth} : {rule.Text}");
            if (string.IsNullOrEmpty(rule.Text) || rule.Text.Contains("[["))
            {
                textHoles.Add($"DepthRuleView(深度{rule.RequiredDepth})");
            }
        }

        while (true)
        {
            var start = (TurnStartResult)facade.BeginTurn();
            var view = facade.CreateView();
            eventsSeen += Walk(start.Events);

            // 継続効果の3本。Key ではなく解決済みの文字列を UI がそのまま出す前提の確認。
            //   DisplayName   … 名札
            //   DetailText    … 中身(量はこの中)
            //   RemainingText … 残り(単位が付いているか)
            foreach (var effect in view.ActiveEffects)
            {
                activeEffectsSeen++;
                if (string.IsNullOrEmpty(effect.DisplayName) || effect.DisplayName.Contains("[["))
                {
                    textHoles.Add($"ActiveEffectStatusView.DisplayName(\"{effect.Key}\")");
                }
                if (string.IsNullOrEmpty(effect.DetailText)
                    || effect.DetailText.Contains("[[") || effect.DetailText.Contains("{"))
                {
                    textHoles.Add($"ActiveEffectStatusView.DetailText(\"{effect.Key}\")");
                }
                if (string.IsNullOrEmpty(effect.RemainingText)
                    || effect.RemainingText.Contains("[[") || effect.RemainingText.Contains("{"))
                {
                    textHoles.Add($"ActiveEffectStatusView.RemainingText(\"{effect.Key}\")");
                }
            }

            // 1ターンに複数回行動する。**ターンの切れ目を知っているのは結果の型だけ**なので、
            // ContinueTurnResult が返る間は同じターンの続きとして打つ。
            // Unity の BattleDriver と同じ形にしてあること(ここが本番の写し)。
            var request = start.BattleActionRequest;
            while (true)
            {
                BattleActionResult answer;
                if (view.CurrentActor == BattleActor.Player)
                {
                    // Unity の HandInputController がやること: 型で分岐して Answer を組む
                    answer = BuildAsUi(request,
                                       ref handBuilt, ref discardSeen, ref depthSeen);
                }
                else
                {
                    answer = enemy.Play(request, view, facade);
                }

                var acted = facade.SubmitAction(answer);
                eventsSeen += Walk(acted.Events);

                if (!(acted is ContinueTurnResult cont)) { break; }

                // 次の行動は**動いた後の盤面**で考える。
                request = cont.BattleActionRequest;
                view = facade.CreateView();
            }

            var end = facade.EndTurn();
            eventsSeen += Walk(end.Events);

            if (end is BattleFinishedResult finished)
            {
                Console.WriteLine($"決着: {finished.Winner} / {view.Turn} ターン");
                break;
            }
        }

        Console.WriteLine($"UI 経路で組んだ手 {handBuilt} / DiscardRequest {discardSeen} / "
                        + $"DepthDirectionRequest {depthSeen} / 歩いたイベント {eventsSeen} / "
                        + $"継続効果 {activeEffectsSeen} 件");

        // 入力持ちカードを一度も踏まずに終わったら検証になっていない
        if (discardSeen == 0 && depthSeen == 0)
        {
            Console.WriteLine("NG: 入力持ちカードを1枚も踏まなかった。seed を変えて回すこと");
            return 1;
        }

        // 表示用の面も、踏まずに終わったら検証になっていない(上と同じ理由)
        if (openingView.DepthRules.Count == 0)
        {
            Console.WriteLine("NG: DepthRules が空。View に深度ルールが載っていない");
            return 1;
        }
        if (activeEffectsSeen == 0)
        {
            Console.WriteLine("NG: 継続効果を1件も踏まなかった。seed を変えて回すこと");
            return 1;
        }
        if (textHoles.Count > 0)
        {
            Console.WriteLine("NG: 解決できていない表示テキストがある(テーブルは internal なので UI 側では直せない)");
            foreach (var hole in textHoles.Distinct()) { Console.WriteLine($"  - {hole}"); }
            return 1;
        }
        Console.WriteLine("OK: 公開面だけで戦闘が最後まで回った");
        return 0;
    }

    /// <summary>Unity の入力側。合法手の先頭を選び、Requests を型で分岐して埋める。</summary>
    private static BattleActionResult BuildAsUi(
        BattleActionRequest request, ref int built, ref int discards, ref int depths)
    {
        var choice = request.BattleActionRequests.First();
        var answers = new List<ChoiceAnswer>();

        if (choice is PlayCardActionChoice play)
        {
            Console.Write("");
            foreach (var r in play.Requests)     // 順序 = RequestId 順。並べ替えない
            {
                switch (r)
                {
                    case DiscardRequest d:              // (b) Count / Candidates が読めるか
                        answers.Add(new DiscardAnswer(  // (d)
                            r.Id, d.Candidates.Take(d.Count).ToList()));
                        discards++;
                        break;

                    case DepthDirectionRequest:         // (c)
                        answers.Add(new DepthDirectionAnswer(r.Id, DepthDirection.Dive)); // (e)
                        depths++;
                        break;

                    default:
                        throw new InvalidOperationException(
                            $"未対応の ChoiceRequest: {r.Kind}");
                }
            }
        }
        built++;
        return new BattleActionResult(choice.ChoiceId, answers);
    }

    /// <summary>演出側。入れ子は BattleEvent.Events を降りるだけ(型 switch は不要)。</summary>
    private static int Walk(IReadOnlyList<BattleEvent> events)
    {
        if (events == null) { return 0; }
        int n = 0;
        foreach (var e in events)
        {
            if (e == null) { continue; }
            n++;
            if (e is HpChangedEvent hp)
            {
                _ = (hp.TargetActor, hp.BaseDamage, hp.FinalDamage, hp.BeforeHp, hp.AfterHp);
            }
            n += Walk(e.Events);
        }
        return n;
    }
}
