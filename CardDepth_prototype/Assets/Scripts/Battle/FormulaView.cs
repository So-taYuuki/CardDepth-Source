using System;
using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.CardUse;

/// <summary>
/// カードを出した後の計算式の表示。ここでも出すだけ。
///
/// <para>
/// <b>式は行ごとに持つ。</b>1手で成立する式は最大2本なので、行は uxml に2本置いてあり、
/// 呼ぶ側が行番号を指定して1本ずつ足していく(2本目は1本目の後から乗る)。
/// </para>
/// <para>
/// <b>値は受け取るだけ。</b>畳む前 / 後は Core のイベント(FormationTerm)が持っている。
/// ここで計算し直さない(決定ノート「式の材料はCoreがイベントに載せる」)。
/// 見せ方は 2026-09-28 に決めた形: 畳んだら「8 → 3」、差は絶対値の記号「|3 − 4|」。
/// </para>
/// </summary>
public sealed class FormulaView
{
	private readonly VisualElement _root;
	private readonly Row[] _rows;

	private FormulaView(VisualElement root, Row[] rows)
	{
		_root = root;
		_rows = rows;
	}

	static public FormulaView Bind(VisualElement root, string windowName)
	{
		var window = root != null ? root.Q<VisualElement>(windowName) : null;
		if(window == null)
		{
            Debug.LogError($"FormulaView: '{windowName}' が見つかりません。");
            return null;
        }

		// 行の名前は _formulaRow0, _formulaRow1, ... の連番。見つかったところまでを使う。
		var found = new System.Collections.Generic.List<Row>();
		for (int i = 0; ; i++)
		{
			var rowElement = window.Q<VisualElement>($"_formulaRow{i}");
			if (rowElement == null) { break; }

			var row = Row.Bind(rowElement);
			if (row == null)
			{
				Debug.LogError($"FormulaView: '_formulaRow{i}' の中のラベルがそろっていません。");
				return null;
			}
			found.Add(row);
		}
		if (found.Count == 0)
		{
			Debug.LogError($"FormulaView: '{windowName}' の中に _formulaRow0 がありません。");
			return null;
		}

		var created = new FormulaView(window, found.ToArray());
		created.Clear();
		created.Hide();
		return created;
	}

	public bool IsOpen { get; private set; }

	/// <summary>置いてある行の数。これを超える本数の式は出せない</summary>
	public int RowCount => _rows.Length;

	public void Show()
	{
		_root.style.display = DisplayStyle.Flex;
		IsOpen = true;
	}

	public void Hide()
	{
		_root.style.display = DisplayStyle.None;
		IsOpen = false;
	}

	/// <summary>全行を消す。次のカード使用の始めに呼ぶ</summary>
	public void Clear()
	{
		foreach (var row in _rows) { row.Clear(); }
	}

	/// <summary>その行を出し、場とカードの数字を入れる</summary>
	public void SetOperands(int row, int fieldNum, int cardNum) => _rows[row].SetOperands(fieldNum, cardNum);

	/// <summary>演算子を入れる。差なら絶対値の記号で囲む</summary>
	public void SetOperator(int row, Formation op) => _rows[row].SetOperator(op);

	/// <summary>答えを入れる。畳んだ(raw と value が違う)ときだけ「raw → value」にする</summary>
	public void SetResult(int row, int raw, int value) => _rows[row].SetResult(raw, value);

	public void SetResultScale(int row, float s) => _rows[row].SetResultScale(s);

	// ───── 畳みの場面(01 計算 → 02 折り返し → 03 着地) ─────

	/// <summary>01 計算: 答えの欄に畳む前の値だけを出す(「→ 値」はまだ出さない)</summary>
	public void SetRawOnly(int row, int raw) => _rows[row].SetResult(raw, raw);

	/// <summary>02 折り返し: 式を隠して段の図に切り替える。札と落ちる数字は出発点に置く</summary>
	public void EnterFold(int row, int raw, int value) => _rows[row].EnterFold(raw, value);

	public void SetFoldTagScale(int row, float s) => _rows[row].SetFoldTagScale(s);

	/// <summary>落ちる道筋の矢印を伸ばす。t = 0 で無し、1 で着地点まで(先端が付く)</summary>
	public void SetFoldArrow(int row, float t) => _rows[row].SetFoldArrow(t);

	/// <summary>落ちる数字を上の段から下の段へ動かす。t = 0 で出発点、1 で着地点</summary>
	public void SetFoldDrop(int row, float t) => _rows[row].SetFoldDrop(t);

	/// <summary>着地: 落ちた数字を畳んだ後の値に替える</summary>
	public void LandFold(int row, int value) => _rows[row].LandFold(value);

	public void SetFoldDropScale(int row, float s) => _rows[row].SetFoldDropScale(s);

	/// <summary>03 着地: 段の図を隠して式に戻す</summary>
	public void ExitFold(int row) => _rows[row].ExitFold();

	public void SetErosion(float t)
	{

	}

	/// <summary>式1本ぶん。uxml の _formulaRowN の中身</summary>
	private sealed class Row
	{
		// 落ちる数字の移動量(px)。**CalculatingPanel.uss の .calc-fold__drop の出発点と
		// 下の線(.calc-fold__line--lower)の位置から決めた値**なので、USS を動かしたら揃えること
		private const float FoldDropX = 90f;
		private const float FoldDropY = 26f;

		// 畳む前の数字の見た目の中心(.calc-fold__raw の left 110 + 幅 40 の半分 / 下寄せ 28px の字の中ほど)。
		// 矢印はここから着地点(中心 + 移動量)へ向けて引く。両端は数字に掛からないよう少し詰める
		private const float RawCenterX = 130f;
		private const float RawCenterY = 16f;
		private const float ArrowInset = 14f;

		private readonly VisualElement _root;
		private readonly VisualElement _content;
		private readonly Label _absOpen, _field, _op, _card, _absClose;
		private readonly VisualElement _result;
		private readonly Label _raw, _arrow, _value;
		private readonly Fold _fold;

		/// <summary>畳みの場面の要素一式(uxml の Fold)</summary>
		private sealed class Fold
		{
			public VisualElement Root;
			public Label UpperTier, LowerTier, Raw, Tag, Drop;
			public VisualElement Arrow, ArrowLine, ArrowHead;
		}

		private Row(VisualElement root, VisualElement content,
			Label absOpen, Label field, Label op, Label card, Label absClose,
			VisualElement result, Label raw, Label arrow, Label value, Fold fold)
		{
			_root = root;
			_content = content;
			_absOpen = absOpen; _field = field; _op = op; _card = card; _absClose = absClose;
			_result = result; _raw = raw; _arrow = arrow; _value = value;
			_fold = fold;
			PlaceFoldArrow();
		}

		/// <summary>
		/// 矢印を数字の出発点から着地点へ向けて置く。**位置・長さ・角度はここだけで決める**
		/// (移動量 FoldDropX / FoldDropY から出すので、着地点を動かしても矢印が付いてくる)。
		/// </summary>
		private void PlaceFoldArrow()
		{
			float length = Mathf.Sqrt(FoldDropX * FoldDropX + FoldDropY * FoldDropY);
			float ux = FoldDropX / length, uy = FoldDropY / length;
			float degrees = Mathf.Atan2(FoldDropY, FoldDropX) * Mathf.Rad2Deg;

			var style = _fold.Arrow.style;
			style.left = RawCenterX + ux * ArrowInset;
			style.top = RawCenterY + uy * ArrowInset - 1f;   // 線の太さ 2px の真ん中を道筋に合わせる
			style.width = length - ArrowInset * 2f;
			style.rotate = new Rotate(new Angle(degrees, AngleUnit.Degree));
		}

		public static Row Bind(VisualElement root)
		{
			// 名前は行の中だけで探す。**2行とも同じ名前なので、根から探してはいけない**(HpBar と同じ)
			var content  = root.Q<VisualElement>("Content");
			var absOpen  = root.Q<Label>("AbsOpen");
			var field    = root.Q<Label>("Field");
			var op       = root.Q<Label>("Op");
			var card     = root.Q<Label>("Card");
			var absClose = root.Q<Label>("AbsClose");
			var result   = root.Q<VisualElement>("Result");
			var raw      = root.Q<Label>("Raw");
			var arrow    = root.Q<Label>("Arrow");
			var value    = root.Q<Label>("Value");
			var fold = new Fold
			{
				Root      = root.Q<VisualElement>("Fold"),
				UpperTier = root.Q<Label>("UpperTier"),
				LowerTier = root.Q<Label>("LowerTier"),
				Raw       = root.Q<Label>("FoldRaw"),
				Tag       = root.Q<Label>("FoldTag"),
				Drop      = root.Q<Label>("FoldDrop"),
				Arrow     = root.Q<VisualElement>("FoldArrow"),
				ArrowLine = root.Q<VisualElement>("FoldArrowLine"),
				ArrowHead = root.Q<VisualElement>("FoldArrowHead"),
			};
			if (content == null || absOpen == null || field == null || op == null || card == null || absClose == null
				|| result == null || raw == null || arrow == null || value == null
				|| fold.Root == null || fold.UpperTier == null || fold.LowerTier == null
				|| fold.Raw == null || fold.Tag == null || fold.Drop == null
				|| fold.Arrow == null || fold.ArrowLine == null || fold.ArrowHead == null) { return null; }

			return new Row(root, content, absOpen, field, op, card, absClose, result, raw, arrow, value, fold);
		}

		public void Clear()
		{
			_field.text = "";
			_card.text = "";
			_op.text = "";
			Display(_absOpen, false);
			Display(_absClose, false);
			Display(_result, false);
			SetResultScale(1f);
			ExitFold();
			Display(_root, false);
		}

		public void EnterFold(int raw, int value)
		{
			// 段の名前・札・移動量は**表示のための数字**。畳んだかどうか、畳んだ後の値は Core が決めている
			_fold.UpperTier.text = TierText(raw);
			_fold.LowerTier.text = TierText(value);
			_fold.Raw.text = raw.ToString();
			_fold.Tag.text = $"−{raw - value}";
			_fold.Drop.text = raw.ToString();
			SetFoldTagScale(0f);
			SetFoldArrow(0f);
			SetFoldDrop(0f);
			SetFoldDropScale(1f);
			Display(_content, false);
			Display(_fold.Root, true);
		}

		public void SetFoldTagScale(float s)
		{
			_fold.Tag.style.scale = new Scale(new Vector3(s, s, 1));
		}

		/// <summary>矢印を左から伸ばす。伸び切ったら先端を出す</summary>
		public void SetFoldArrow(float t)
		{
			_fold.ArrowLine.style.width = Length.Percent(Mathf.Clamp01(t) * 100f);
			Display(_fold.ArrowHead, t >= 1f);
		}

		public void SetFoldDrop(float t)
		{
			_fold.Drop.style.translate = new Translate(FoldDropX * t, FoldDropY * t);
		}

		public void LandFold(int value)
		{
			_fold.Drop.text = value.ToString();
		}

		public void SetFoldDropScale(float s)
		{
			_fold.Drop.style.scale = new Scale(new Vector3(s, s, 1));
		}

		public void ExitFold()
		{
			Display(_fold.Root, false);
			Display(_content, true);
		}

		/// <summary>その数が入る5の区切り。6 → 「5–9 の段」、12 → 「10–14 の段」</summary>
		private static string TierText(int n)
		{
			int low = n / 5 * 5;
			return $"{low}–{low + 4} の段";
		}

		public void SetOperands(int fieldNum, int cardNum)
		{
			_field.text = fieldNum.ToString();
			_card.text = cardNum.ToString();
			Display(_root, true);
		}

		public void SetOperator(Formation op)
		{
			_op.text = op switch
			{
				Formation.Sum => "+",
				Formation.Subtraction => "−",
				Formation.Multiplication => "×",
				_ => throw new NotSupportedException($"未対応の演算: {op}")
			};

			// 差は |F − C|。記号の有無は演算の書き方であって、値の計算はしていない
			bool abs = op == Formation.Subtraction;
			Display(_absOpen, abs);
			Display(_absClose, abs);
		}

		public void SetResult(int raw, int value)
		{
			_raw.text = raw.ToString();
			bool folded = raw != value;
			_value.text = folded ? value.ToString() : "";
			Display(_arrow, folded);
			Display(_value, folded);
			Display(_result, true);
		}

		public void SetResultScale(float s)
		{
			_result.style.scale = new Scale(new Vector3(s, s, 1));
		}

		private static void Display(VisualElement e, bool on)
		{
			e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
		}
	}
}
