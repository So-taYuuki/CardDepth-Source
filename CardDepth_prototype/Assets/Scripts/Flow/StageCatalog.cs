using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ステージの表。**どのステージがどの遭遇・どの敵の思考で戦うかを持つだけ。**
///
/// <para>
/// ステージ = 使うデッキの単位(2026-11-03・本人)。デッキは Core の遭遇(<c>BattleStartRequest.EncounterId</c>)が選ぶので、
/// ここは遭遇の ID を持つ。遭遇を増やす / デッキの中身を変えるのは Core の担当で、ここは並べ方と見せ方だけ。
/// 名前と説明は見た目の判断なので、コードではなくこのアセットに持たせる(<see cref="EffectEmblems"/> と同じ)。
/// </para>
/// </summary>
[CreateAssetMenu(fileName = "StageCatalog", menuName = "CardDepth/Stage Catalog")]
public sealed class StageCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Stage
    {
        [Tooltip("クリアを覚える名前(StageProgress の鍵)。表の中で重ならないこと。変えるとそれまでのクリアは引き継がれない")]
        [SerializeField] private string _key;

        [Tooltip("この行が開く条件: ここに書いた Key のステージをクリアしたら選べる。空なら最初から選べる(2026-12-01)")]
        [SerializeField] private string _unlockedBy;

        [Tooltip("選ぶ画面に出す名前")]
        [SerializeField] private string _title;

        [Tooltip("選ぶ画面に出す説明")]
        [TextArea, SerializeField] private string _description;

        [Tooltip("BattleStartRequest に渡す遭遇の ID(Core の BattleFacadeFactory が知っている名前。debug_001 / depth6_001)")]
        [SerializeField] private string _encounterId;

        [Tooltip("敵の思考。使える名前は CpuAgent.Names")]
        [SerializeField] private string _enemyCpuName;

        public string Key => _key;
        public string UnlockedBy => _unlockedBy;
        public string Title => _title;
        public string Description => _description;
        public string EncounterId => _encounterId;
        public string EnemyCpuName => _enemyCpuName;
    }

    [SerializeField] private Stage[] _stages = Array.Empty<Stage>();

    public IReadOnlyList<Stage> Stages => _stages;

    /// <summary>
    /// 勝ち抜きの次の行 = <paramref name="cleared"/> をクリアすると開く行(表の上から最初の1つ)。無ければ null。
    /// 「次」を並び順ではなく解放の条件で決めるのは、表の並べ替えで勝ち抜きの順が崩れないようにするため。
    /// </summary>
    public Stage NextAfter(Stage cleared)
    {
        if (cleared == null || string.IsNullOrEmpty(cleared.Key)) { return null; }
        foreach (var stage in _stages)
        {
            if (stage != null && stage.UnlockedBy == cleared.Key) { return stage; }
        }
        return null;
    }
}
