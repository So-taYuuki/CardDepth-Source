using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 深度ファネル(デザイン案 _1 p4)。**段数ぶんの板と破線を並べ、いまの段に色と矢印を付ける。**
///
/// <para>
/// <b>段数は値から作る。</b>4段で決め打ちしない(→ Unity接続メモ §2-7)。
/// 最大深度は Core のデータ(深度ルールの最大 RequiredDepth)で決まるので、
/// 呼ぶ側は <c>view.DepthReached.Length - 1</c> を渡す。
/// </para>
/// <para>
/// <c>HpBar</c> と同じく <c>BattleView</c> を知らない(値は呼ぶ側が渡す)。
/// 見た目(素材・色)は Depth.uss、位置と大きさはここ。
/// </para>
/// <para>
/// 配置は素材 <c>units/README.txt</c> の式どおり。段 i(0 始まり)ごとに
/// <c>s = 0.86^i</c>、<c>x = 155(1 - s) / 2</c>、<c>y = 18.5(1 - s) / (1 - 0.86)</c>。
/// **縮小率や間隔を段ごとに変えると破線の端点が合わなくなる。**
/// </para>
/// <para>
/// <b>改良2(A5・2026-10-18)。</b>入れ物に <c>depth-funnel--v004</c> が付いているとき(本番の HUD だけ)は、
/// 素材 v004 の ui-colors 見本の形にする: 段を状態で塗り分け(通った / いま / まだ)、輪郭を付け、
/// 右に矢印・段の番号・踏破の印の点を並べる。付いていないとき(Demo v001)は前のまま。
/// 右側の部品の位置は、本人が選んだ試作(Sessions/画像/2026-10-16_深度ファネル改良の試作.html の改良2)と同じ値。
/// </para>
/// </summary>
public sealed class DepthFunnel
{
	// 素材(units/layout.json)の値。
	private const float CanvasWidth = 155f;
	private const float CanvasHeight = 32f;
	private const float StepY = 18.5f;
	private const float NextScale = 0.86f;

	// 板の見えている部分の縦の中央(奥の辺 y=1.5 と手前の辺 y=11.53 の間)。矢印をここに合わせる。
	private const float PanelMidY = 6.5f;
	private const float ArrowGap = 4f;
	private const float ArrowHeight = 24f;     // Depth.uss の .depth-arrow の height と揃える

	// 改良2 の右側の列(素材の座標 = 幅 155 のキャンバスと同じ単位)。試作の値。
	private const string V004Class = "depth-funnel--v004";
	private const float PointerX = 158f;          // 矢印(Unit_Arrow 121×101 を 0.105 倍)
	private const float PointerScale = 0.105f;
	private const float PointerTipY = 52f;        // 矢印の先端の高さ(元の 101 のうち)。段の中央に合わせる
	private const float NumberX = 178f;           // 数字(1字 500×815 の箱を 0.0115 倍)
	private const float NumberScale = 0.0115f;
	private const float NumberAboveMid = 4.45f;   // 字の上端が段の中央からどれだけ上か
	private const float MarkCenterX = 191f;       // 印の点
	private const float MarkRadius = 3.6f;
	private const float SideWidth = 197f;         // 右の列まで含めた幅(押せる範囲もここまで)
	private const float LegendGap = 4f;           // 凡例とファネルの下端の間(画面の px)
	private const int NumberedDepths = 6;         // 素材の数字は 1〜6

	private readonly Button _root;
	private readonly float _scale;
	private readonly bool _v004;
	private readonly Label _arrow;
	private readonly VisualElement _pointer;
	private readonly VisualElement _legend;
	private readonly List<VisualElement> _panels = new List<VisualElement>();
	private readonly List<VisualElement> _playerMarks = new List<VisualElement>();
	private readonly List<VisualElement> _enemyMarks = new List<VisualElement>();

	// いま並べてある段数。**段数が変わったときだけ作り直す**(→ Unity接続メモ §3-9)。
	private int _builtCount = -1;

	private DepthFunnel(Button root, float scale)
	{
		_root = root;
		_scale = scale;
		_v004 = root.ClassListContains(V004Class);
		_arrow = new Label("◀");
		_arrow.AddToClassList("depth-arrow");

		if (_v004)
		{
			_pointer = NewPart("depth-pointer");
			_pointer.Add(NewPart("depth-pointer__outline"));
			_pointer.Add(NewPart("depth-pointer__fill"));
			_legend = NewLegend();
		}
	}

	/// <param name="scale">素材の原寸(幅 155)に対する表示倍率。</param>
	public static DepthFunnel Bind(VisualElement root, string name, float scale)
	{
		var funnel = root != null ? root.Q<Button>(name) : null;
		if (funnel == null)
		{
			Debug.LogError($"DepthFunnel: '{name}' (Button) が見つかりません。");
			return null;
		}

		return new DepthFunnel(funnel, scale);
	}

	/// <param name="depth">いまの深度(1 始まり)。</param>
	/// <param name="maxDepth">最大深度 = 段数。</param>
	/// <param name="playerMarks">深度ごとの自分の踏破の印(添字 = 深度・[0] は使わない)。改良2 のときだけ使う。null なら点を出さない。</param>
	/// <param name="enemyMarks">同じく相手の印。</param>
	public void Render(int depth, int maxDepth, bool[] playerMarks = null, bool[] enemyMarks = null)
	{
		if (maxDepth < 1)
		{
			// 段が無いステージ。黙って空の枠を出さない。
			_root.style.display = DisplayStyle.None;
			return;
		}

		_root.style.display = DisplayStyle.Flex;
		if (maxDepth != _builtCount) { Build(maxDepth); }

		int current = depth - 1;
		for (int i = 0; i < _panels.Count; i++)
		{
			_panels[i].EnableInClassList("depth-panel--current", i == current);
			// 改良2 の色分け。前の見た目(Demo)には --passed の色が無いので付けても変わらない
			_panels[i].EnableInClassList("depth-panel--passed", i < current);
		}

		if (_v004)
		{
			for (int i = 0; i < _playerMarks.Count; i++)
			{
				// 1つの段の印の持ち主は1人(後から通った側が上書きする・Core の BreakThroughState)
				_playerMarks[i].style.display = Has(playerMarks, i + 1) ? DisplayStyle.Flex : DisplayStyle.None;
				_enemyMarks[i].style.display = Has(enemyMarks, i + 1) ? DisplayStyle.Flex : DisplayStyle.None;
			}
		}

		var pointer = _v004 ? _pointer : _arrow;
		bool inRange = current >= 0 && current < maxDepth;
		pointer.style.display = inRange ? DisplayStyle.Flex : DisplayStyle.None;
		if (!inRange) { return; }

		float s = ScaleAt(current);
		float midY = OffsetY(s) + PanelMidY * s;
		if (_v004)
		{
			// 矢印は右の列(数字の左)。どの段でも同じ x にそろえる
			_pointer.style.top = _scale * (midY - PointerTipY * PointerScale);
			return;
		}

		// 矢印は板の右端のすぐ外、板の縦の中央。
		_arrow.style.left = _scale * (OffsetX(s) + CanvasWidth * s) + ArrowGap;
		_arrow.style.top = _scale * midY - ArrowHeight / 2f;
	}

	private static bool Has(bool[] marks, int depth) => marks != null && depth < marks.Length && marks[depth];

	private void Build(int count)
	{
		_root.Clear();
		_panels.Clear();
		_playerMarks.Clear();
		_enemyMarks.Clear();

		// **破線を先に足す。**後から足した子が手前に描かれるので、板が破線の上に乗る。
		// 最後の段は次の段が無いので破線を付けない。
		for (int i = 0; i < count - 1; i++)
		{
			_root.Add(Place(NewPart("depth-connector"), i));
		}

		for (int i = 0; i < count; i++)
		{
			// 改良2 は輪郭を別に敷く(素材の板は塗りと輪郭が1本のパスなので、色を分けられない)
			if (_v004) { _root.Add(Place(NewPart("depth-panel-outline"), i)); }

			var panel = Place(NewPart("depth-panel"), i);
			_panels.Add(panel);
			_root.Add(panel);
		}

		if (_v004) { BuildSide(count); }
		else { _root.Add(_arrow); }

		// 子はすべて absolute なので、入れ物の大きさは自分で決める(押せる範囲 = ファネル全体)。
		float last = ScaleAt(count - 1);
		_root.style.width = _scale * (_v004 ? SideWidth : CanvasWidth);
		_root.style.height = _scale * (OffsetY(last) + CanvasHeight * last);

		if (_v004)
		{
			_legend.style.left = 0;
			_legend.style.top = _scale * (OffsetY(last) + CanvasHeight * last) + LegendGap;
			_root.Add(_legend);
		}

		_builtCount = count;
	}

	/// <summary>改良2 の右の列: 段ごとの番号と印の点、いまの段の矢印。</summary>
	private void BuildSide(int count)
	{
		for (int i = 0; i < count; i++)
		{
			float s = ScaleAt(i);
			float midY = OffsetY(s) + PanelMidY * s;
			int depth = i + 1;

			if (depth <= NumberedDepths)
			{
				var number = NewPart("depth-number");
				number.AddToClassList("depth-number--" + depth);
				number.style.left = _scale * NumberX;
				number.style.top = _scale * (midY - NumberAboveMid);
				number.style.width = _scale * 500f * NumberScale;
				number.style.height = _scale * 815f * NumberScale;
				_root.Add(number);
			}

			_playerMarks.Add(AddMark("depth-mark--player", midY));
			_enemyMarks.Add(AddMark("depth-mark--enemy", midY));
		}

		_pointer.style.left = _scale * PointerX;
		_pointer.style.width = _scale * 121f * PointerScale;
		_pointer.style.height = _scale * 101f * PointerScale;
		_root.Add(_pointer);
	}

	private VisualElement AddMark(string ownerClass, float midY)
	{
		var mark = NewPart("depth-mark");
		mark.AddToClassList(ownerClass);
		mark.style.left = _scale * (MarkCenterX - MarkRadius);
		mark.style.top = _scale * (midY - MarkRadius);
		mark.style.width = _scale * MarkRadius * 2f;
		mark.style.height = _scale * MarkRadius * 2f;
		mark.style.display = DisplayStyle.None;
		_root.Add(mark);
		return mark;
	}

	/// <summary>凡例「● 自分 ● 相手」。点が小さいので、色の意味を画面に置く(試作の改良2 と同じ)。</summary>
	private static VisualElement NewLegend()
	{
		var legend = NewPart("depth-legend");
		legend.pickingMode = PickingMode.Ignore;
		legend.Add(LegendLabel("踏破の印"));
		legend.Add(LegendDot("depth-mark--player"));
		legend.Add(LegendLabel("自分"));
		legend.Add(LegendDot("depth-mark--enemy"));
		legend.Add(LegendLabel("相手"));
		return legend;
	}

	private static Label LegendLabel(string text)
	{
		var label = new Label(text);
		label.AddToClassList("depth-legend__label");
		label.pickingMode = PickingMode.Ignore;
		return label;
	}

	private static VisualElement LegendDot(string ownerClass)
	{
		var dot = NewPart("depth-mark");
		dot.AddToClassList(ownerClass);
		dot.AddToClassList("depth-legend__dot");
		dot.pickingMode = PickingMode.Ignore;
		return dot;
	}

	private static VisualElement NewPart(string className)
	{
		var part = new VisualElement();
		part.AddToClassList(className);
		return part;
	}

	/// <summary>段 i の位置と大きさを入れる。板と破線は同じキャンバス(155×32)なので同じ式。</summary>
	private VisualElement Place(VisualElement part, int index)
	{
		float s = ScaleAt(index);
		part.style.left = _scale * OffsetX(s);
		part.style.top = _scale * OffsetY(s);
		part.style.width = _scale * CanvasWidth * s;
		part.style.height = _scale * CanvasHeight * s;
		return part;
	}

	private static float ScaleAt(int index) => (float)Math.Pow(NextScale, index);
	private static float OffsetX(float s) => CanvasWidth * (1f - s) / 2f;
	private static float OffsetY(float s) => StepY * (1f - s) / (1f - NextScale);
}
