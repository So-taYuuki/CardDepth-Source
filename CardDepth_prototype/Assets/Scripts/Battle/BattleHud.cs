using System;
using UnityEngine;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Battle.ForUnity;
using UnityEngine.UIElements;

public sealed class BattleHud : MonoBehaviour
{
	[SerializeField] private UIDocument _document;

	private Label _turn, _depth, _playerHp,
		_enemyHp, _currentActor, _playerHandCount, _enemyHandCount, _fieldCardsCount,
		_deckCount, _playerSkillCD, _enemySkillCD, _activeEffectCount;

	// Turn の丸。手番の色はクラスの付け替えだけで出す(色の値は Theme.uss、形は Turn.uss)。
	// Demo v001 の uxml には無いので null のまま。
	private VisualElement _turnBadge;
	private const string TurnPlayerClass = "turn--player";
	private const string TurnEnemyClass = "turn--enemy";

	// uxml の中の要素に紐づくだけなので、インスペクタで割り当てるものは増えない。
	private HpBar _playerHpBar, _enemyHpBar;
	private InformationPanel _information;
	private ActiveEffectWindow _activeEffects;
	private ActiveEffectDetailWindow _activeEffectDetail;
	private DepthFunnel _depthFunnel;
	private DepthRuleWindow _depthRules;
	private BattleResultView _battleResult;
	private EndTurnSeal _endTurnSeal;

	// 深度ファネルの表示倍率(素材の原寸 155×32 に対して)。4段で幅 279px・高さ約 123px。
	// 左上に置くので、カード効果の窓(top: 150px)に掛からない大きさにしてある。
	private const float DepthFunnelScale = 1.8f;

	private bool _bound;

	/// <summary>
	/// 根さえ取れていれば使う。**個々のラベルが無いことは失敗にしない。**
	/// レイアウトから値を1つ外すたびに HUD 全体が止まると、画面を削れなくなるため。
	/// </summary>
	private bool _isUsable;

	private bool Bind()
	{
		if (_bound) { return _isUsable; }
		_bound = true;

		var root = _document != null ? _document.rootVisualElement : null;
		if (root == null)
		{
			Debug.LogError("BattleHud: UIDocument が未設定か、まだ構築されていない。", this);
			return false;
		}

        _turn = GetLabel(root, "_turn");
        // 吹き出し(InfoBalloons)の画面では、深度・HP・自分の手札・CD は置いていない(10-13 に外した)。
        // 深度はファネル、HP はバーで見えているので、無くても警告にしない。Demo v001 の文字のパネルには残っている。
        _depth = GetLabel(root, "_depth", optional: true);
        _playerHp = GetLabel(root, "_playerHp", optional: true);
        _enemyHp = GetLabel(root, "_enemyHp", optional: true);
        _turnBadge = root.Q<VisualElement>("_turnBadge");
        // 丸があるレイアウトでは手番は色で出すので、「User:」の文字は置いていない(警告も出さない)。
        if (_turnBadge == null) { _currentActor = GetLabel(root, "_currentActor"); }
        _playerHandCount = GetLabel(root, "_playerHandCount", optional: true);
        _enemyHandCount = GetLabel(root, "_enemyHandCount");
        _fieldCardsCount = GetLabel(root, "_fieldCardsCount");
        _deckCount = GetLabel(root, "_deckCount");
        _playerSkillCD = GetLabel(root, "_playerSkillCD", optional: true);
        _enemySkillCD = GetLabel(root, "_enemySkillCD", optional: true);
        // 吹き出しにだけある(Demo v001 には無い)。
        _activeEffectCount = GetLabel(root, "_activeEffectCount", optional: true);

        // 相手側は右端から減る。素材は共通で、寄せる向きだけ変わる。
        _playerHpBar = HpBar.Bind(root, "PlayerHpBar", fillFromRight: false, popupBelow: false);
        _enemyHpBar = HpBar.Bind(root, "EnemyHpBar", fillFromRight: true, popupBelow: true);

        _information = InformationPanel.Bind(root, "_informationButton", "_informationPanel");
        // 一覧は「押された」ことだけを知らせ、詳細の出し方は知らない。繋ぐのはここ。
        // 窓(_activeEffectPanel)を開く / 閉じるのは HUD ではなく、スフィアを押す側の担当。
        // 詳細の欄は Demo v001 のレイアウトにだけある。本番は各行に中身まで出すので置いていない(10-15・本人の A)。
        // 無ければ一覧の行は押せない作りになる(onPicked が null)。
        if (root.Q<VisualElement>("_activeEffectDetail") != null)
        {
            _activeEffectDetail = ActiveEffectDetailWindow.Bind(root, "_activeEffectDetail");
        }
        _activeEffects = ActiveEffectWindow.Bind(
            root, "_activeEffectWindow", "_activeEffectEmpty",
            _activeEffectDetail != null ? effect => _activeEffectDetail.Show(effect) : (Action<ActiveEffectStatusView>)null);

        _depthFunnel = DepthFunnel.Bind(root, "_depthFunnel", DepthFunnelScale);
        // 窓(_depthRulePanel)を開く / 閉じるのは HUD ではなく、ファネルを押す側(DepthRuleSelection)の担当。
        // 到達した段の Label は本番のレイアウトにだけある(Demo には無い)。
        _depthRules = DepthRuleWindow.Bind(root, "_depthRuleList", "_depthRuleRange");

        _battleResult = BattleResultView.Bind(root, "_battleResult");

        // ターン終了の印章(素材 TealUI v002)。印章の部品が無いレイアウト(前のボタン・Demo)では null
        _endTurnSeal = EndTurnSeal.Bind(root);

		_isUsable = true;
		return _isUsable;
    }

	public void Render(BattleView view)
	{
		if(!Bind()) { return; }
		SetText(_turn, view.Turn.ToString());
		SetText(_depth, view.Depth.ToString());
        SetText(_playerHp, $"{view.PlayerHp}/{view.MaxPlayerHp}");
        SetText(_enemyHp, $"{view.EnemyHp}/{view.MaxEnemyHp}");
		SetText(_currentActor, view.CurrentActor.ToString());
		SetText(_playerHandCount, view.PlayerHand.Count.ToString());
		SetText(_enemyHandCount, view.EnemyHand.Count.ToString());
		SetText(_fieldCardsCount, view.FieldCards.Count.ToString());
		SetText(_deckCount, view.DeckCount.ToString());
		SetText(_playerSkillCD, view.PlayerSkillCD.ToString());
		SetText(_enemySkillCD, view.EnemySkillCD.ToString());
		SetText(_activeEffectCount, view.ActiveEffects.Count.ToString());
		RenderTurnSide(view.CurrentActor);

		// Bind に失敗していたら null。そのときは既に LogError が出ている。
		_playerHpBar?.Render(view.PlayerHp, view.MaxPlayerHp);
		_enemyHpBar?.Render(view.EnemyHp, view.MaxEnemyHp);
		// 盤面が動いたら詳細は閉じる。**開いたまま残すと、消えた効果の説明が残る。**
		_activeEffectDetail?.Hide();
		_activeEffects?.Render(view.ActiveEffects);

		// 段数は値から作る(4段で決め打ちしない)。DepthReached は「添字 = 深度」で [0] が未使用。
		// 踏破の印も同じ添字。改良2 の見た目(本番の HUD)のときだけ点として出る。両者の印は画面に出ている情報。
		_depthFunnel?.Render(view.Depth, view.DepthReached.Length - 1,
			view.DepthPlayerBreakThrough, view.DepthEnemyBreakThrough);
		_depthRules?.Render(view.Depth, view.DepthReached.Length - 1, view.DepthRules);

		// このターンに出せる残りのカード(Core が数えた値)。自分の手番だけ点ける
		_endTurnSeal?.Render(view.CardPlaysLeft, view.CurrentActor == BattleActor.Player);
    }

	/// <summary>
	/// その側の HP バー。演出(HpChangePresenter)が、盤面の確定より先にバーを動かすために使う。
	/// **作るのと持つのはこのクラスだけ**(HpBar.Bind を2か所で呼ぶと、同じ要素の持ち主が2つになる)。
	/// 最後の Render が同じ値で上書きするので、演出の後に二重に動くことはない。
	/// </summary>
	public HpBar HpBarOf(BattleActor actor)
	{
		if (!Bind()) { return null; }
		return actor == BattleActor.Player ? _playerHpBar : _enemyHpBar;
	}

	/// <summary>
	/// 決着の画面を出す。BattleDriver が、キャラクターの勝利 / 敗北の動きが決まった後に呼ぶ。
	/// 「もう一度」を押されたら <paramref name="onRestart"/> を、「ステージ選択へ」を押されたら <paramref name="onBackToMenu"/> を呼ぶ
	/// (何をするかは呼ぶ側が決める)。<paramref name="onBackToMenu"/> が null ならそのボタンは出ない。
	/// </summary>
	public void ShowBattleResult(BattleResultType result, BattleView view, Action onRestart, Action onBackToMenu = null, Action onNext = null)
	{
		if (!Bind()) { return; }
		_battleResult?.Show(result, view, onRestart, onBackToMenu, onNext);
	}

	/// <summary>
	/// 丸の色を手番に合わせる。**2つのクラスは必ず片方だけ付いている**状態にする
	/// (両方付くと USS の後勝ちで色が決まり、手番と食い違って見える)。
	/// </summary>
	private void RenderTurnSide(BattleActor actor)
	{
		if (_turnBadge == null) { return; }
		bool isPlayer = actor == BattleActor.Player;
		_turnBadge.EnableInClassList(TurnPlayerClass, isPlayer);
		_turnBadge.EnableInClassList(TurnEnemyClass, !isPlayer);
	}

	/// <summary>そのレイアウトに置いていない値は、黙って飛ばす。</summary>
	private static void SetText(Label label, string value)
	{
		if (label == null) { return; }
		label.text = value;
	}

	/// <param name="optional">
	/// レイアウトによって置いたり置かなかったりすると**分かっている**値。無くても警告しない。
	/// 綴り間違いも黙るので、付けるのは理由をコメントに書ける値だけにする。
	/// </param>
	private Label GetLabel(VisualElement  root,  string name, bool optional = false)
	{
		var label = root.Q<Label>(name);

		if(label == null && !optional)
		{
			// **エラーではなく警告。**情報ウィンドウへ移した値はここに来る。
			// 綴り間違いも同じ経路で出るので、消さずに残しておくこと。
			Debug.LogWarning($"BattleHud: '{name}' Label が無いので出しません。", this);
		}

		return label;
	}
}
