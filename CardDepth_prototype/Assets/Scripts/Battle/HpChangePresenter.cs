using System.Collections;
using UnityEngine;
using BattleLogic.Core.Battle;                 // BattleActor
using DG.Tweening;

/// <summary>
/// HP の変化1回ぶんの演出(工程4)。監督(BattleEventPlayer)から HpChangedEvent ごとに呼ばれる。
///
/// <para>
/// 対象の HP バーの横に変化量が出て、同時にバーが縮む(伸びる)。
/// **中央から飛ばさない**(2026-09-29 決定: 届け方は ①)。
/// 式の結果は中央、HP の変化量はバーの横、と場所で分けて「計算結果とダメージ量は別」を見せる。
/// </para>
/// <para>
/// **カード以外の HP 変化も同じ見せ方になる。**深度の税・継続ダメージ・反射も同じイベントで来るため。
/// カードの子として来たときは、式の演出が終わってから呼ばれる(木の順番)。
/// </para>
/// <para>
/// **イベントではなく数字を受け取る。**イベントから数字を取り出すのは振り分け役(BattleEventPlayer)。
/// こうしておくと仮再生からも同じ口を呼べる(HpChangedEvent は Unity 側で作れない)。
/// </para>
/// </summary>
public sealed class HpChangePresenter : MonoBehaviour
{
    [SerializeField] private BattleHud _hud;

    [Header("手触り")]
    [Tooltip("変化量が膨らんで出る時間。バーもこの頭で動き始める(バーの動きは HpBar.uss の transition 0.25 秒)")]
    [SerializeField] private float _popSeconds = 0.25f;

    [Tooltip("変化量を見せておく時間。バーが縮み切るのもこの間")]
    [SerializeField] private float _holdSeconds = 0.45f;

    [Tooltip("変化量が消える時間")]
    [SerializeField] private float _fadeSeconds = 0.15f;

    /// <param name="target">HP が変わった側</param>
    /// <param name="afterHp">変化の後の HP(バーはこの値まで動く)</param>
    /// <param name="amount">見せる量(ダメージ量 / 回復量)。**Core が出した値をそのまま渡す**</param>
    /// <param name="heal">回復か。HP が増えたかどうかで呼ぶ側が決める</param>
    /// <param name="maxHp">その側の最大 HP</param>
    public IEnumerator Play(BattleActor target, int afterHp, int amount, bool heal, int maxHp)
    {
        var bar = _hud != null ? _hud.HpBarOf(target) : null;
        if (bar == null)
        {
            Debug.LogError("HpChangePresenter: _hud が未設定か、HP バーが取れない。", this);
            yield break;
        }

        var seq = DOTween.Sequence().SetLink(gameObject)
            // 出す: 変化量とバーを**同じ合図**で動かし始める
            .AppendCallback(() =>
            {
                bar.ShowPopup(amount, heal);
                bar.Render(afterHp, maxHp);
            })
            .Append(DOVirtual.Float(0f, 1f, _popSeconds, bar.SetPopupScale).SetEase(Ease.OutBack))
            .AppendInterval(_holdSeconds)
            .Append(DOVirtual.Float(1f, 0f, _fadeSeconds, bar.SetPopupOpacity))
            .AppendCallback(bar.HidePopup);

        yield return seq.WaitForCompletion();
    }

    // ───── 仮再生(見た目の調整用) ─────
    // 値は仮。バーは次の本物の Render で正しい値に戻る。

    [ContextMenu("仮再生/相手に 5 ダメージ(100 → 95)")]
    private void PreviewEnemyDamage() => Preview(BattleActor.Enemy, 95, 5, false);

    [ContextMenu("仮再生/自分に 12 ダメージ(100 → 88)")]
    private void PreviewPlayerDamage() => Preview(BattleActor.Player, 88, 12, false);

    [ContextMenu("仮再生/自分が 3 回復(88 → 91)")]
    private void PreviewPlayerHeal() => Preview(BattleActor.Player, 91, 3, true);

    private void Preview(BattleActor target, int afterHp, int amount, bool heal)
    {
        if (!Application.isPlaying) { Debug.LogWarning("Play 中に使うこと", this); return; }
        StartCoroutine(Play(target, afterHp, amount, heal, 100));
    }
}
