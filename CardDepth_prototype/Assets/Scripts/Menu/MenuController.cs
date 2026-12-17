using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// タイトル・遊び方・ステージ選択。**画面を切り替えて、選ばれたステージを SceneFlow に渡すだけ。**
///
/// <para>
/// 3つの画面は同じ UIDocument(<c>Menu.uxml</c>)の中にあり、クラス <c>menu__screen--shown</c> の付け替えで切り替える。
/// ステージの並びは <see cref="StageCatalog"/> から作る(ここにステージを直に書かない)。
/// 戦闘のことは知らない: 選んだ行を <see cref="SceneFlow.StartStage"/> に渡すまで。
/// </para>
/// <para>
/// 2026-12-01(本人: 遊び方 + 勝ち抜き): 遊び方のページは uxml の <c>_menuHowToPages</c> の子を1枚ずつ見せる(中身は uxml に書く = 見た目の側)。
/// 初めて「はじめる」を押したときだけ、遊び方を挟んでからステージ選択へ行く(見たかどうかは <see cref="StageProgress"/>)。
/// まだ開いていないステージは鍵付きで押せない(開いているかの判断は <see cref="StageProgress.IsOpen"/>)。
/// </para>
/// </summary>
[RequireComponent(typeof(UIDocument))]
public sealed class MenuController : MonoBehaviour
{
    private const string ShownClass = "menu__screen--shown";
    private const string PageShownClass = "menu-howto__page--shown";
    private const string LockedClass = "menu-stage--locked";
    private const string ClearedClass = "menu-stage--cleared";

    [SerializeField] private StageCatalog _catalog;

    [Tooltip("0 なら選ぶたびに乱数。0 以外ならどのステージもこの seed で始める(撮影用・11-04。手順書 → Sessions/_撮影の手順書_seed1154)")]
    [SerializeField] private ulong _fixedSeed;

    private VisualElement _titleScreen;
    private VisualElement _howToScreen;
    private VisualElement _selectScreen;
    private VisualElement _stageList;
    private Button _howToPrev;
    private Button _howToNext;
    private Label _howToCount;
    private readonly List<VisualElement> _howToPages = new List<VisualElement>();
    private int _howToIndex;
    private MenuScreen _howToReturnsTo = MenuScreen.StageSelect;   // 遊び方を閉じたら、どこへ戻るか
    private bool _leaving;   // 押してからシーンが変わるまでの間に、もう一度押されないように

    private void OnEnable()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        _titleScreen = root.Q<VisualElement>("_menuTitleScreen");
        _howToScreen = root.Q<VisualElement>("_menuHowToScreen");
        _selectScreen = root.Q<VisualElement>("_menuSelectScreen");
        _stageList = root.Q<VisualElement>("_menuStageList");
        var pages = root.Q<VisualElement>("_menuHowToPages");
        _howToPrev = root.Q<Button>("_menuHowToPrev");
        _howToNext = root.Q<Button>("_menuHowToNext");
        _howToCount = root.Q<Label>("_menuHowToCount");
        var howToSkip = root.Q<Button>("_menuHowToSkip");
        var start = root.Q<Button>("_menuStart");
        var titleHowTo = root.Q<Button>("_menuTitleHowTo");
        var quit = root.Q<Button>("_menuQuit");
        var selectHowTo = root.Q<Button>("_menuSelectHowTo");
        var back = root.Q<Button>("_menuBack");

        if (_titleScreen == null || _howToScreen == null || _selectScreen == null || _stageList == null
            || pages == null || _howToPrev == null || _howToNext == null || _howToCount == null || howToSkip == null
            || start == null || titleHowTo == null || quit == null || selectHowTo == null || back == null)
        {
            Debug.LogError("MenuController: Menu.uxml の要素(_menuTitleScreen / _menuHowToScreen / _menuSelectScreen / _menuStageList / "
                + "_menuHowToPages / _menuHowToPrev / _menuHowToNext / _menuHowToCount / _menuHowToSkip / "
                + "_menuStart / _menuTitleHowTo / _menuQuit / _menuSelectHowTo / _menuBack)が揃っていません。", this);
            return;
        }
        if (_catalog == null)
        {
            Debug.LogError("MenuController: _catalog(StageCatalog)が未設定。インスペクタで割り当てること。", this);
            return;
        }

        _howToPages.Clear();
        foreach (var page in pages.Children()) { _howToPages.Add(page); }

        start.clicked += () =>
        {
            if (StageProgress.HasSeenHowTo) { Show(MenuScreen.StageSelect); }
            else { OpenHowTo(MenuScreen.StageSelect); }
        };
        titleHowTo.clicked += () => OpenHowTo(MenuScreen.Title);
        selectHowTo.clicked += () => OpenHowTo(MenuScreen.StageSelect);
        back.clicked += () => Show(MenuScreen.Title);
        _howToPrev.clicked += () => ShowPage(_howToIndex - 1);
        _howToNext.clicked += () =>
        {
            if (_howToIndex + 1 < _howToPages.Count) { ShowPage(_howToIndex + 1); }
            else { CloseHowTo(); }
        };
        howToSkip.clicked += CloseHowTo;

        // ブラウザの中では Application.Quit が何もしないので、押しても何も起きないボタンは出さない
#if UNITY_WEBGL && !UNITY_EDITOR
        quit.style.display = DisplayStyle.None;
#else
        quit.clicked += Application.Quit;   // エディタでは何も起きない
#endif

        BuildStageList();
        Show(SceneFlow.MenuOpensAt);
    }

    private void BuildStageList()
    {
        _stageList.Clear();
        foreach (var stage in _catalog.Stages)
        {
            if (stage == null) { continue; }

            var card = new Button();
            card.AddToClassList("menu-stage");

            var title = new Label(stage.Title);
            title.AddToClassList("menu-stage__title");
            card.Add(title);

            var description = new Label(stage.Description);
            description.AddToClassList("menu-stage__description");
            card.Add(description);

            if (!StageProgress.IsOpen(stage))
            {
                // 鍵付き: 何をすれば開くかだけ書いて、押せなくする
                card.AddToClassList(LockedClass);
                card.SetEnabled(false);
                var hint = new Label($"「{TitleOfKey(stage.UnlockedBy)}」をクリアすると選べます");
                hint.AddToClassList("menu-stage__state");
                card.Add(hint);
                _stageList.Add(card);
                continue;
            }

            if (StageProgress.IsCleared(stage.Key))
            {
                card.AddToClassList(ClearedClass);
                var cleared = new Label("クリア済み");
                cleared.AddToClassList("menu-stage__state");
                card.Add(cleared);
            }

            var picked = stage;   // ラムダに渡す行を固定する
            card.clicked += () => Pick(picked);
            _stageList.Add(card);
        }
    }

    private string TitleOfKey(string key)
    {
        foreach (var stage in _catalog.Stages)
        {
            if (stage != null && stage.Key == key) { return stage.Title; }
        }
        return key;   // 表に無い Key(書き間違い)はそのまま出す。押せないままなので気付ける
    }

    private void Pick(StageCatalog.Stage stage)
    {
        if (_leaving) { return; }
        _leaving = true;
        ulong seed = _fixedSeed != 0 ? _fixedSeed : SceneFlow.NewSeed();
        SceneFlow.StartStage(_catalog, stage, seed);
    }

    private void OpenHowTo(MenuScreen returnsTo)
    {
        _howToReturnsTo = returnsTo;
        Show(MenuScreen.HowTo);
    }

    private void CloseHowTo()
    {
        StageProgress.MarkSeenHowTo();
        Show(_howToReturnsTo);
    }

    private void ShowPage(int index)
    {
        if (_howToPages.Count == 0) { return; }
        _howToIndex = Mathf.Clamp(index, 0, _howToPages.Count - 1);
        for (int i = 0; i < _howToPages.Count; i++)
        {
            _howToPages[i].EnableInClassList(PageShownClass, i == _howToIndex);
        }
        bool last = _howToIndex == _howToPages.Count - 1;
        _howToPrev.SetEnabled(_howToIndex > 0);
        _howToNext.text = last ? "とじる" : "つぎへ";
        _howToCount.text = $"{_howToIndex + 1} / {_howToPages.Count}";
    }

    private void Show(MenuScreen screen)
    {
        if (screen == MenuScreen.HowTo) { ShowPage(0); }
        _titleScreen.EnableInClassList(ShownClass, screen == MenuScreen.Title);
        _howToScreen.EnableInClassList(ShownClass, screen == MenuScreen.HowTo);
        _selectScreen.EnableInClassList(ShownClass, screen == MenuScreen.StageSelect);
    }
}
