using UnityEngine.SceneManagement;
using BattleLogic.Core.Battle;   // BattleResultType

/// <summary>メニューを開いたときに出す画面。</summary>
public enum MenuScreen
{
    Title,
    HowTo,
    StageSelect,
}

/// <summary>
/// 画面の移り方。**シーンの名前と「どこへ行くか」をここ1か所に持つ。**
///
/// <para>
/// タイトル → (遊び方)→ ステージ選択 → 戦闘(2026-11-03・本人が決めた形: タイトルと選択は Menu のシーンの中で UI を切り替え、戦闘は Battle_Main)。
/// メニューと戦闘はお互いを知らない。どちらもここを呼ぶだけ。
/// シーンは名前で読むので、**両方ともビルド設定に入っていること**(Menu が 0 番)。
/// </para>
/// <para>
/// 2026-12-01: 勝ち抜き(本人: 2ステージ + おまけ)。今どのステージを戦っているかをここで覚え、
/// 勝ったらクリアを <see cref="StageProgress"/> に書き、次の行(<see cref="StageCatalog.NextAfter"/>)へ進める。
/// 表はメニューが持っているので、ステージを始めるときに表ごと受け取る(戦闘のシーンは表を知らないまま)。
/// </para>
/// </summary>
public static class SceneFlow
{
    public const string MenuScene = "Menu";
    public const string BattleScene = "Battle_Main";

    /// <summary>次に Menu を読んだとき、どの画面から開くか。決着の画面から戻るときだけ StageSelect になる。</summary>
    public static MenuScreen MenuOpensAt { get; private set; } = MenuScreen.Title;

    // 今戦っているステージと、その表。エディタで Battle_Main を直接 Play したときは null(勝ち抜きの外)
    private static StageCatalog _catalog;
    private static StageCatalog.Stage _current;

    /// <summary>表の行を選んで戦闘を始める。<paramref name="seed"/> は配りの種(<see cref="NewSeed"/> か撮影用の固定値)。</summary>
    public static void StartStage(StageCatalog catalog, StageCatalog.Stage stage, ulong seed)
    {
        _catalog = catalog;
        _current = stage;
        ToBattle(new BattleSetup(stage.Title, stage.EncounterId, stage.EnemyCpuName, seed));
    }

    /// <summary>選んだステージで戦闘を始める。</summary>
    public static void ToBattle(BattleSetup setup)
    {
        BattleSelection.Set(setup);
        SceneManager.LoadScene(BattleScene);
    }

    /// <summary>
    /// 決着したら呼ぶ。勝っていれば今のステージをクリア済みにする。
    /// 決着の画面を出す**前に**呼ぶこと(<see cref="HasNextStage"/> がクリアを見て決まるため)。
    /// </summary>
    public static void FinishStage(BattleResultType result)
    {
        if (_current == null) { return; }
        if (result == BattleResultType.PlayerWin) { StageProgress.MarkCleared(_current.Key); }
    }

    /// <summary>
    /// 決着の画面に「次のステージへ」を出すか。今のステージをクリアしていて、次の行があるとき。
    /// 前にクリア済みのステージなら、今回負けても出る(次の行はもう開いているので、選択の画面へ戻らずに進めるように)。
    /// </summary>
    public static bool HasNextStage
        => _current != null && _catalog != null
           && StageProgress.IsCleared(_current.Key)
           && _catalog.NextAfter(_current) != null;

    /// <summary>勝ち抜きの次のステージを、新しい配りで始める。次が無ければステージ選択へ戻る。</summary>
    public static void ToNextStage()
    {
        var next = HasNextStage ? _catalog.NextAfter(_current) : null;
        if (next == null) { ToStageSelect(); return; }
        StartStage(_catalog, next, NewSeed());
    }

    /// <summary>決着の画面から、ステージ選択へ戻る。</summary>
    public static void ToStageSelect()
    {
        MenuOpensAt = MenuScreen.StageSelect;
        SceneManager.LoadScene(MenuScene);
    }

    // 選ぶたびに配りを変える(11-03)。値は BattleDriver の開始ログに出るので、同じ戦闘はその seed で再現できる。
    // 時刻から種を取る System.Random を1つだけ持つ(呼ぶたびに作ると、同じ瞬間に同じ値が出る)。
    // 12-01 に MenuController から移した(「次のステージへ」も新しい配りで始めるため)
    private static readonly System.Random SeedSource = new System.Random();

    public static ulong NewSeed() => (ulong)SeedSource.Next(1, int.MaxValue);
}
