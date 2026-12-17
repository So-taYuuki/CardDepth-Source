using System;
using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.Battle;             // BattleResultType
using BattleLogic.Core.Battle.ForUnity;    // BattleView

/// <summary>
/// 決着の画面。**出すだけ。**
///
/// <para>
/// 勝ち負けの判定はしない(Core の <c>BattleFinishedResult.Winner</c> をそのまま受け取る)。
/// 「もう一度」を押されたら、渡された処理を呼ぶだけ(シーンの読み直しは BattleDriver が持つ)。
/// <see cref="CardEffectWindow"/> と同じく、MonoBehaviour ではない Bind / Show / Hide だけの形。
/// </para>
/// <para>
/// 見た目は2つある。本番と Test は <c>BattleResultScreen.uxml</c> / <c>.uss</c>(2026-10-18・WIN / LOSE の画像・帯・札)、
/// Demo は前の <c>BattleResultWindow.uxml</c> / <c>BattleResult.uss</c>(仮の窓)。どちらも要素の名前
/// <c>_battleResultTitle</c> / <c>_battleResultDetail</c> / <c>_battleResultRestart</c> は同じ。
/// WIN / LOSE の画像は USS が勝ち負けのクラスで出すので、ここは文字とクラスを入れるだけ(画像の画面では文字を USS が隠す)。
/// </para>
/// <para>
/// 札(<c>_battleResultPlayerHp</c> / <c>_battleResultEnemyHp</c>)と出るときの動き(<c>.battle-result</c>)は
/// 新しい画面にしか無い。無ければ前の窓として、HP を説明の行にまとめて出す。
/// </para>
/// </summary>
public sealed class BattleResultView
{
    private const string WinClass = "battle-result__title--win";
    private const string LoseClass = "battle-result__title--lose";
    private const string ScreenClass = "battle-result";
    private const string EnterClass = "battle-result--enter";
    // 出る前の状態(EnterClass)を1度描かせてから外す。すぐ外すと transition が動かない。
    private const long EnterDelayMs = 50;

    private readonly VisualElement _overlay;
    private readonly Label _title;
    private readonly Label _detail;
    private readonly Label _playerHp;   // 新しい画面だけ。無ければ null
    private readonly Label _enemyHp;    // 同上
    private readonly VisualElement _screen;   // 同上(出るときの動きを付ける要素)
    private readonly Button _backToMenu;      // 「ステージ選択へ」(11-03)。新しい画面だけ。無ければ null
    private readonly Button _next;            // 「次のステージへ」(12-01)。新しい画面だけ。無ければ null
    private Action _onRestart;
    private Action _onBackToMenu;
    private Action _onNext;

    private BattleResultView(VisualElement overlay, Label title, Label detail, Button restart)
    {
        _overlay = overlay;
        _title = title;
        _detail = detail;
        _playerHp = overlay.Q<Label>("_battleResultPlayerHp");
        _enemyHp = overlay.Q<Label>("_battleResultEnemyHp");
        _screen = overlay.Q<VisualElement>(className: ScreenClass);
        _backToMenu = overlay.Q<Button>("_battleResultBackToMenu");
        _next = overlay.Q<Button>("_battleResultNext");
        restart.clicked += () => _onRestart?.Invoke();
        if (_backToMenu != null) { _backToMenu.clicked += () => _onBackToMenu?.Invoke(); }
        if (_next != null) { _next.clicked += () => _onNext?.Invoke(); }
    }

    /// <param name="overlayName">画面全体を覆う要素(ルートの uxml の <c>_battleResult</c>)</param>
    public static BattleResultView Bind(VisualElement root, string overlayName)
    {
        var overlay = root != null ? root.Q<VisualElement>(overlayName) : null;
        if (overlay == null)
        {
            Debug.LogError($"BattleResultView: '{overlayName}' が見つかりません。");
            return null;
        }

        var title = overlay.Q<Label>("_battleResultTitle");
        var detail = overlay.Q<Label>("_battleResultDetail");
        var restart = overlay.Q<Button>("_battleResultRestart");
        if (title == null || detail == null || restart == null)
        {
            Debug.LogError($"BattleResultView: '{overlayName}' の中に _battleResultTitle / _battleResultDetail / _battleResultRestart が揃っていません。");
            return null;
        }

        var created = new BattleResultView(overlay, title, detail, restart);
        created.Hide();     // uxml の初期値に依存しないよう、閉じた状態から始める
        return created;
    }

    /// <param name="onRestart">「もう一度」を押されたときの処理</param>
    /// <param name="onBackToMenu">「ステージ選択へ」を押されたときの処理。null ならボタンを隠す(戻り先の無い Demo など)</param>
    /// <param name="onNext">「次のステージへ」を押されたときの処理(12-01・勝ち抜き)。null ならボタンを隠す。出すかどうかは呼ぶ側が決める</param>
    public void Show(BattleResultType result, BattleView view, Action onRestart, Action onBackToMenu = null, Action onNext = null)
    {
        _onRestart = onRestart;
        _onBackToMenu = onBackToMenu;
        _onNext = onNext;
        if (_backToMenu != null) { _backToMenu.style.display = onBackToMenu != null ? DisplayStyle.Flex : DisplayStyle.None; }
        if (_next != null) { _next.style.display = onNext != null ? DisplayStyle.Flex : DisplayStyle.None; }

        _title.text = TitleOf(result);
        _title.EnableInClassList(WinClass, result == BattleResultType.PlayerWin);
        _title.EnableInClassList(LoseClass, result == BattleResultType.EnemyWin);

        if (_playerHp != null && _enemyHp != null)
        {
            _detail.text = view != null ? $"{view.Turn} ターンで決着" : string.Empty;
            _playerHp.text = view != null ? $"HP {view.PlayerHp} / {view.MaxPlayerHp}" : string.Empty;
            _enemyHp.text = view != null ? $"HP {view.EnemyHp} / {view.MaxEnemyHp}" : string.Empty;
        }
        else
        {
            _detail.text = view != null
                ? $"{view.Turn} ターンで決着\n自分 {view.PlayerHp}/{view.MaxPlayerHp}    相手 {view.EnemyHp}/{view.MaxEnemyHp}"
                : string.Empty;
        }

        if (_screen != null)
        {
            _screen.AddToClassList(EnterClass);
            _screen.schedule.Execute(() => _screen.RemoveFromClassList(EnterClass)).StartingIn(EnterDelayMs);
        }

        _overlay.style.display = DisplayStyle.Flex;
    }

    public void Hide()
    {
        _overlay.style.display = DisplayStyle.None;
        _onRestart = null;
        _onBackToMenu = null;
        _onNext = null;
    }

    private static string TitleOf(BattleResultType result)
    {
        switch (result)
        {
            case BattleResultType.PlayerWin: return "勝利";
            case BattleResultType.EnemyWin: return "敗北";
            case BattleResultType.Draw: return "引き分け";
            case BattleResultType.TurnLimit: return "ターン切れ";   // WinJudge: CurrentTurn > 100
            default: return result.ToString();
        }
    }
}
