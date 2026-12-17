using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 計算の手がかり(検証中・2026-10-18)。FieldTop と Target の数字を UI の行に出し、
/// 間に「＋ − ×」と、選んでいる手札のカードの数字を並べる。
///
/// <para>
/// <b>答えは計算しない。</b>どの演算で出せるかの正本は Core(成立判定)で、Unity が和・差・積を計算すると
/// ルールの写しになる。ここは「どの数字とどの数字を、どの演算でつなぐか」という式の形だけを見せる。
/// 演算の丸にマウスを乗せると、その演算の説明(5 で割った余りなど)を文で出す。
/// </para>
/// <para>
/// 値の入り口は2つ: 盤面の数字は <see cref="TableObjects"/> が <see cref="Show"/> で渡す(卓の数字と同じ経路)、
/// 手札の数字は <see cref="CardSelection.SelectionChanged"/> で受ける。<c>BattleView</c> は知らない。
/// UXML に <c>_formulaHint</c> が無いレイアウト(本番・Demo)では何もしない。
/// </para>
/// </summary>
public sealed class FormulaHintView : MonoBehaviour
{
	[SerializeField] private UIDocument _document;
	[Tooltip("選んでいる手札。無ければ手札の欄は「?」のまま")]
	[SerializeField] private CardSelection _selection;

	private const string Unknown = "?";

	// 演算の説明。**ルールの文の写し**なので、成立判定(Core の EstablishmentDefault)を変えたらここも直す
	private const string SumTip = "和: (FieldTop + 手札) を 5 で割った余りが Target と同じなら出せる";
	private const string SubTip = "差: FieldTop と手札の差(大きい方 − 小さい方)が Target と同じなら出せる";
	private const string MulTip = "積: (FieldTop × 手札) を 5 で割った余りが Target と同じなら出せる";

	private Label _fieldTop;
	private Label _hand;
	private Label _target;
	private Label _tip;
	private bool _bound;
	private bool _usable;

	private void OnEnable()
	{
		if (_selection != null) { _selection.SelectionChanged += OnSelectionChanged; }
	}

	private void OnDisable()
	{
		if (_selection != null) { _selection.SelectionChanged -= OnSelectionChanged; }
	}

	/// <summary>盤面の数字。<see cref="TableObjects.Render"/> から呼ばれる。</summary>
	public void Show(int target, int fieldTop)
	{
		if (!Bind()) { return; }
		_target.text = target.ToString();
		_fieldTop.text = fieldTop.ToString();
	}

	private void OnSelectionChanged(CardObject card)
	{
		if (!Bind()) { return; }
		_hand.text = card != null ? card.Card.CardNumber.ToString() : Unknown;
	}

	private bool Bind()
	{
		if (_bound) { return _usable; }
		_bound = true;

		var root = _document != null ? _document.rootVisualElement : null;
		var row = root != null ? root.Q<VisualElement>("_formulaHint") : null;
		if (row == null) { return false; }   // このレイアウトには手がかりの行が無い

		_fieldTop = row.Q<Label>("_formulaHintFieldTop");
		_hand = row.Q<Label>("_formulaHintHand");
		_target = row.Q<Label>("_formulaHintTarget");
		_tip = row.Q<Label>("_formulaHintTip");
		if (_fieldTop == null || _hand == null || _target == null || _tip == null)
		{
			Debug.LogError("FormulaHintView: _formulaHint の中の Label が足りない(FieldTop / Hand / Target / Tip)。", this);
			return false;
		}

		_hand.text = Unknown;
		_tip.style.display = DisplayStyle.None;
		HookTip(row.Q<VisualElement>("_formulaOpSum"), SumTip);
		HookTip(row.Q<VisualElement>("_formulaOpSub"), SubTip);
		HookTip(row.Q<VisualElement>("_formulaOpMul"), MulTip);

		_usable = true;
		return true;
	}

	/// <summary>演算の丸にマウスが乗っている間だけ説明を出す。</summary>
	private void HookTip(VisualElement op, string text)
	{
		if (op == null) { return; }
		op.RegisterCallback<PointerEnterEvent>(_ =>
		{
			_tip.text = text;
			_tip.style.display = DisplayStyle.Flex;
		});
		op.RegisterCallback<PointerLeaveEvent>(_ => _tip.style.display = DisplayStyle.None);
	}
}
