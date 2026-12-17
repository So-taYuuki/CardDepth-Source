/// <summary>
/// メニューで選んだステージを、戦闘のシーンへ渡す入れ物。**static なので、シーンを読み替えても残る。**
///
/// <para>
/// 書くのは <see cref="SceneFlow.ToBattle"/>、読むのは BattleDriver だけ。
/// **読んでも消さない**: 決着の画面の「もう一度」はシーンを読み直すので、消すと2戦目から選んだステージが外れる。
/// </para>
/// <para>
/// 何も選ばれていない(エディタで Battle_Main を直接 Play した)ときは、BattleDriver はインスペクタの欄の値で始める。
/// エディタは Play に入るたびにドメインを読み直す設定(EnterPlayModeOptions = 0)なので、前の Play の値は残らない。
/// この設定を変えてドメインの読み直しを切るなら、Play の始めに <see cref="Clear"/> を呼ぶ口が要る。
/// </para>
/// </summary>
public static class BattleSelection
{
    private static BattleSetup _current;

    public static void Set(BattleSetup setup) => _current = setup;

    public static void Clear() => _current = null;

    public static bool TryGet(out BattleSetup setup)
    {
        setup = _current;
        return setup != null;
    }
}

/// <summary>
/// 戦闘を始めるのに要る値のうち、ステージで変わるもの。BattleDriver が <see cref="StageCatalog"/> を知らずに済むように、
/// 表の行からこの形に写して渡す。
/// </summary>
public sealed class BattleSetup
{
    public string StageTitle { get; }
    public string EncounterId { get; }
    public string EnemyCpuName { get; }

    /// <summary>
    /// 配りの乱数の種。ステージを選んだときに1回だけ決める(11-03・本人の判断: 選ぶたびに乱数・ログに出す)。
    /// 「もう一度」は同じ値を読むので、同じ配りで戦い直す。BattleDriver の開始ログに出るので、その値で同じ戦闘を再現できる。
    /// </summary>
    public ulong Seed { get; }

    public BattleSetup(string stageTitle, string encounterId, string enemyCpuName, ulong seed)
    {
        StageTitle = stageTitle;
        EncounterId = encounterId;
        EnemyCpuName = enemyCpuName;
        Seed = seed;
    }
}
