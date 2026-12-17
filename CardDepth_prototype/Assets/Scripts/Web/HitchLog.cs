using UnityEngine;

/// <summary>
/// 画面が止まった瞬間を console に残す(2026-11-11)。**URL に `hitch=1` を付けたときだけ動く。**付けなければ何も作らない。
///
/// 動機: WebGL で「初めての深度に移る前に約 1 秒止まる」の原因がコードを読んでも特定できなかった
/// (深度の環境に置物・Volume は割り当てられておらず、柱と岩は深度1から同じ材質で描かれている)。
/// 演出の監督(BattleEventPlayer)はイベントごとに console へ1行出しているので、
/// その並びの中に「どのイベントの後で何秒止まったか」を差し込めば、止まった場所が読める。
///
/// 1 フレームの経過(timeScale に左右されない unscaledDeltaTime)が閾値を超えたら1行出す。
/// 演出を速める(PresentationFastForward)の影響は受けない。
/// </summary>
public sealed class HitchLog : MonoBehaviour
{
    private const float Threshold = 0.15f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        string url = Application.absoluteURL ?? "";
        if (!url.Contains("hitch=1")) { return; }
        var go = new GameObject("HitchLog");
        DontDestroyOnLoad(go);
        go.AddComponent<HitchLog>();
        Debug.Log($"[Hitch] 記録を始める(1 フレーム {Threshold} 秒より長い止まりを出す)");
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt > Threshold)
        {
            Debug.Log($"[Hitch] {dt:F2} 秒止まった(frame {Time.frameCount} / {Time.realtimeSinceStartup:F1} 秒の時点)");   // console だけの文。画面の字体に無い字を足さない
        }
    }
}
