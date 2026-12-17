using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using BattleLogic.Core.Battle.ForUnity;

/// <summary>
/// 深度ルールの一覧(デザイン案 _1 p7 / 本番は素材 WindowParts v002 の「深度の効果」)。
/// **深度ごとに1行、その深度に書かれているルールの文を並べる。**
///
/// <para>
/// 文は <c>DepthRuleView.Text</c>(Core が解決済み)をそのまま出す。UI で組み立て直さない。
/// 段数は値から作る(4段で決め打ちしない → Unity接続メモ §2-7)。
/// </para>
/// <para>
/// ⚠ <b>「いま効いているか」は出さない。</b>View はそれを持っていない(→ Unity接続メモ §8-3)。
/// <c>RequiredDepth &lt;= Depth</c> は深度条件を満たしているだけで、ターゲット系は上の段に負けるし、
/// 条件付きは不発になりうる。
/// だから印は深度の条件だけで付ける: **いまの深度の行(現在)/ 深度条件を満たした範囲(到達した段)/ 満たしていない行(範囲外)。**
/// 範囲を「効いている」と書かないこと(10-15 に本人が「到達した段」の言い方を選んだ)。
/// </para>
/// <para>
/// 1行は「メーターの区切り + 行の箱」。メーター(左の縦の棒)は行の境目に合わせて塗るので、行ごとに区切りを持たせ、
/// 範囲内の行の区切りを塗る(行の箱の分 / 下の行との間の分を別々に)。**どれを見せるかはレイアウト(USS)が決める**:
/// Demo v001 はメーター・札を隠す(Depth.uss)、本番は見せる(DepthEffectWindow.uss)。
/// </para>
/// <para>
/// 窓(<c>_depthRulePanel</c>)を開く / 閉じるはこのクラスの担当ではない(<see cref="DepthRuleSelection"/>)。
/// </para>
/// </summary>
public sealed class DepthRuleWindow
{
	private sealed class Row
	{
		internal VisualElement Line;    // メーターの区切り + 行の箱
		internal VisualElement Root;    // 行の箱
		internal Label Depth;           // 「深度 N」
		internal Label Note;            // 「(いまの深度)」。Demo の文字のまま残す
		internal Label Badge;           // 「現在」(範囲外の行は空)
	}

	private readonly VisualElement _list;
	private readonly Label _range;      // 「深度 1〜N」。無いレイアウト(Demo)では null
	private readonly List<Row> _rows = new List<Row>();

	// いま並べてある形。**深度ルールは戦闘中に変わらない**(エンカウントの定義から来る)ので、
	// 段数とルール数が変わったときだけ作り直す(→ Unity接続メモ §3-9)。
	private int _builtMaxDepth = -1;
	private int _builtRuleCount = -1;

	private DepthRuleWindow(VisualElement list, Label range)
	{
		_list = list;
		_range = range;
	}

	/// <param name="listName">行を並べる要素(uxml では ScrollView)。</param>
	/// <param name="rangeName">到達した段を出す Label。無ければ出さない。</param>
	public static DepthRuleWindow Bind(VisualElement root, string listName, string rangeName = null)
	{
		var list = root != null ? root.Q<VisualElement>(listName) : null;
		if (list == null)
		{
			Debug.LogError($"DepthRuleWindow: '{listName}' が見つかりません。");
			return null;
		}

		var range = rangeName != null ? root.Q<Label>(rangeName) : null;
		return new DepthRuleWindow(list, range);
	}

	/// <param name="depth">いまの深度(1 始まり)。</param>
	/// <param name="maxDepth">最大深度 = 行数。</param>
	public void Render(int depth, int maxDepth, IReadOnlyList<DepthRuleView> rules)
	{
		int ruleCount = rules != null ? rules.Count : 0;
		if (maxDepth != _builtMaxDepth || ruleCount != _builtRuleCount)
		{
			Build(maxDepth, rules);
		}

		if (_range != null)
		{
			_range.text = depth > 1 ? $"深度 1〜{depth}" : "深度 1";
		}

		for (int i = 0; i < _rows.Count; i++)
		{
			var row = _rows[i];
			int rowDepth = i + 1;
			bool current = rowDepth == depth;
			bool outside = rowDepth > depth;

			// **色だけに頼らない。**いまの深度は文字でも「いまの深度」「現在」と出したうえで、クラスでも分ける。
			// 範囲外の行は札の文字を出さず、行の色(クラス)だけで分ける(11-01・本人「範囲外はいらない」)
			row.Depth.text = $"深度 {rowDepth}";
			row.Note.text = current ? "(いまの深度)" : "";
			row.Badge.text = current ? "現在" : "";

			row.Root.EnableInClassList("depth-rule__row--current", current);
			row.Root.EnableInClassList("depth-rule__row--outside", outside);

			// メーター: 行の箱の分は範囲内なら塗る。下の行との間の分は、下の行も範囲内なら塗る(境目で切る)
			row.Line.EnableInClassList("depth-rule__line--fill-row", !outside);
			row.Line.EnableInClassList("depth-rule__line--fill-gap", rowDepth < depth);
		}
	}

	private void Build(int maxDepth, IReadOnlyList<DepthRuleView> rules)
	{
		_list.Clear();
		_rows.Clear();

		for (int d = 1; d <= maxDepth; d++)
		{
			var row = new Row
			{
				Line = new VisualElement(),
				Root = new VisualElement(),
				Depth = new Label(),
				Note = new Label(),
				Badge = new Label(),
			};

			row.Line.AddToClassList("depth-rule__line");
			row.Line.EnableInClassList("depth-rule__line--first", d == 1);
			row.Line.EnableInClassList("depth-rule__line--last", d == maxDepth);

			// メーターの区切り: 行の箱の分と、下の行との間の分
			var meter = new VisualElement();
			meter.AddToClassList("depth-rule__meter");
			var meterRow = new VisualElement();
			meterRow.AddToClassList("depth-rule__meter-row");
			var meterGap = new VisualElement();
			meterGap.AddToClassList("depth-rule__meter-gap");
			meter.Add(meterRow);
			meter.Add(meterGap);
			row.Line.Add(meter);

			var head = new VisualElement();
			head.AddToClassList("depth-rule__head");
			row.Root.AddToClassList("depth-rule__row");
			row.Depth.AddToClassList("depth-rule__depth");
			row.Note.AddToClassList("depth-rule__note");
			row.Badge.AddToClassList("depth-rule__badge");
			head.Add(row.Depth);
			head.Add(row.Note);
			head.Add(row.Badge);
			row.Root.Add(head);

			// 1つの深度にルールが複数書かれていることがある(深度3に目標変更と税が同居する)。
			// 並び順は Core が返した順のまま。
			bool any = false;
			if (rules != null)
			{
				foreach (var rule in rules)
				{
					if (rule.RequiredDepth != d) { continue; }

					var text = new Label(rule.Text);
					text.AddToClassList("depth-rule__text");
					row.Root.Add(text);
					any = true;
				}
			}

			if (!any)
			{
				var none = new Label("ルールなし");
				none.AddToClassList("depth-rule__none");
				row.Root.Add(none);
			}

			row.Line.Add(row.Root);
			_rows.Add(row);
			_list.Add(row.Line);
		}

		_builtMaxDepth = maxDepth;
		_builtRuleCount = rules != null ? rules.Count : 0;
	}
}
