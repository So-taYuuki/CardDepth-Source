using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.Cards.Effects.PlayerChoice;
using BattleLogic.Core.CPU;
using UnityEngine;
using static BattleLogic.Core.Battle.ForUnity.BattleFlowResult;
using Debug = UnityEngine.Debug;

/// <summary>
/// 計測用: URL に <c>?cpubench=1</c> を付けて開いたときだけ、敵の思考時間を測って console に出す。
///
/// WebGL では敵の思考が画面と同じスレッドで走る(<c>BattleDriver.StartCpu</c>)ので、
/// ビルドの設定(Code Optimization・IL2CPP の Code Generation)で画面の止まる時間が変わりうる。
/// 本人の操作で1戦すると seed がタイトルで毎回変わり、同じ局面の比較にならない(11-04)。
/// そこで、**決まった seed の対戦を画面とは別に回し、<see cref="CpuAgent.Play"/> だけを測る**。
///
/// - 自分側は合法手の先頭を選ぶ(<c>Tools/PublicSurfaceProbe</c> と同じ)。敵は本番と同じ CPU
/// - pimc5 に時間の打ち切りは無いので、どのビルドでも同じ計算をする。決着とターン数が揃うことで確かめる
/// - 1手ごとに1フレーム返すので、計測中も画面は止まりきらない(ただし1手の間は止まる)
/// - URL に付けないときは何もしない。エディタでは URL が空なので動かない
/// </summary>
public sealed class CpuThinkBench : MonoBehaviour
{
    const string Encounter = "debug_001";
    const string PlayerSkill = "debug_skill001";
    static readonly ulong[] Seeds = { 1111, 1112, 1113 };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        string url = Application.absoluteURL ?? "";
        if (!url.Contains("cpubench=")) return;
        var go = new GameObject("CpuThinkBench");
        DontDestroyOnLoad(go);
        go.AddComponent<CpuThinkBench>();
    }

    IEnumerator Start()
    {
        yield return null;
        string cpuName = CpuAgent.ShippingName;
        Debug.Log($"[CpuThinkBench] 開始 cpu={cpuName} / 遭遇={Encounter} / seed={string.Join(",", Seeds)}");

        var all = new List<double>();
        foreach (var seed in Seeds)
        {
            var facade = new BattleFacadeFactory().Create(new BattleStartRequest(Encounter, PlayerSkill, seed));
            var enemy = CpuAgent.Create(cpuName);
            var times = new List<double>();
            string outcome = "?";
            int turn = 0;

            while (true)
            {
                var start = (TurnStartResult)facade.BeginTurn();
                var view = facade.CreateView();
                var request = start.BattleActionRequest;
                while (true)
                {
                    BattleActionResult answer;
                    if (view.CurrentActor == BattleActor.Player)
                    {
                        answer = FirstChoice(request);
                    }
                    else
                    {
                        var sw = Stopwatch.StartNew();
                        answer = enemy.Play(request, view, facade);
                        times.Add(sw.Elapsed.TotalMilliseconds);
                        yield return null;
                    }

                    var acted = facade.SubmitAction(answer);
                    if (!(acted is ContinueTurnResult cont)) break;
                    request = cont.BattleActionRequest;
                    view = facade.CreateView();
                }

                var end = facade.EndTurn();
                turn = view.Turn;
                if (end is BattleFinishedResult finished) { outcome = finished.Winner.ToString(); break; }
            }

            all.AddRange(times);
            Debug.Log($"[CpuThinkBench] seed={seed} 決着={outcome} / {turn} ターン / " + Summary(times));
        }

        Debug.Log("[CpuThinkBench] 全体 " + Summary(all));
        Debug.Log("[CpuThinkBench] 終了");
    }

    static string Summary(List<double> ms)
    {
        if (ms.Count == 0) return "敵の手 0";
        var sorted = ms.OrderBy(x => x).ToList();
        double median = sorted[sorted.Count / 2];
        return $"敵の手 {ms.Count} / 合計 {ms.Sum():F0}ms / 平均 {ms.Average():F0}ms / 中央 {median:F0}ms / 最大 {sorted[sorted.Count - 1]:F0}ms";
    }

    /// <summary>自分側: 合法手の先頭を選び、入力が要るカードは決まった答えで埋める(PublicSurfaceProbe と同じ)。</summary>
    static BattleActionResult FirstChoice(BattleActionRequest request)
    {
        var choice = request.BattleActionRequests.First();
        var answers = new List<ChoiceAnswer>();
        if (choice is PlayCardActionChoice play)
        {
            foreach (var r in play.Requests)
            {
                switch (r)
                {
                    case DiscardRequest d:
                        answers.Add(new DiscardAnswer(r.Id, d.Candidates.Take(d.Count).ToList()));
                        break;
                    case DepthDirectionRequest:
                        answers.Add(new DepthDirectionAnswer(r.Id, DepthDirection.Dive));
                        break;
                    default:
                        throw new System.InvalidOperationException($"未対応の ChoiceRequest: {r.Kind}");
                }
            }
        }
        return new BattleActionResult(choice.ChoiceId, answers);
    }
}
