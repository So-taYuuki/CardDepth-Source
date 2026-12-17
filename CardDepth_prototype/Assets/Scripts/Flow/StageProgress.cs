using UnityEngine;

/// <summary>
/// どのステージをクリアしたか、遊び方を見たか。**覚えておくだけ。**
///
/// <para>
/// 2026-12-01・Web 版の最終形(本人: 遊び方 + 2ステージの勝ち抜き + おまけの深度6)。
/// 置き場は PlayerPrefs。WebGL ではブラウザの中(IndexedDB)に残るので、読み込み直しても解放が消えない。
/// どのステージが「開いている」かの判断もここに置く(<see cref="IsOpen"/>)。表(<see cref="StageCatalog"/>)は並べ方と見せ方だけを持ち、進み具合を知らない。
/// </para>
/// <para>
/// 鍵の名前は <c>CardDepth.</c> で始める。ステージの鍵は表の <see cref="StageCatalog.Stage.Key"/>。
/// <b>表の Key を変えると、それまでのクリアは引き継がれない</b>(別のステージとして扱う)。
/// </para>
/// </summary>
public static class StageProgress
{
    private const string ClearedPrefix = "CardDepth.StageCleared.";
    private const string SeenHowToKey = "CardDepth.SeenHowTo";

    public static bool IsCleared(string stageKey)
        => !string.IsNullOrEmpty(stageKey) && PlayerPrefs.GetInt(ClearedPrefix + stageKey, 0) == 1;

    public static void MarkCleared(string stageKey)
    {
        if (string.IsNullOrEmpty(stageKey)) { return; }
        PlayerPrefs.SetInt(ClearedPrefix + stageKey, 1);
        PlayerPrefs.Save();   // WebGL は Save を呼ばないとブラウザに書かれないことがある
    }

    /// <summary>選べるか。解放の条件が無い行は最初から開いている。</summary>
    public static bool IsOpen(StageCatalog.Stage stage)
        => stage != null && (string.IsNullOrEmpty(stage.UnlockedBy) || IsCleared(stage.UnlockedBy));

    public static bool HasSeenHowTo => PlayerPrefs.GetInt(SeenHowToKey, 0) == 1;

    public static void MarkSeenHowTo()
    {
        PlayerPrefs.SetInt(SeenHowToKey, 1);
        PlayerPrefs.Save();
    }
}
