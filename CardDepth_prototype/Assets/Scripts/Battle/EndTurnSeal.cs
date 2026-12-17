using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// ターン終了の印章(素材 TealUI v002・2026-10-20)の動き。**輪を回すことと、残りのカードの枠を点けることだけ**を持つ。
///
/// <para>
/// 押したときの処理は今まで通り <see cref="HandInputController"/>(<c>_endTurnButton.clicked</c>)。
/// 押せるかどうかも同じく <c>SetEnabled</c> で決まり、ここはそれを読むだけ(押せる間だけ輪が回る)。
/// </para>
/// <para>
/// 残りの枚数は <c>BattleView.CardPlaysLeft</c>(Core・今の手番の側の残り)。
/// **数えるのは Core**で、ここは受け取った数だけ枠を点ける(「3枚まで」「スキルは数えない」を Unity に写さない)。
/// 点けるのは自分の手番だけ(相手の手番の残りは出さない)。
/// </para>
/// <para>
/// <c>BattleHud</c> が Bind して Render を呼ぶ(<c>DepthFunnel</c> と同じく <c>BattleView</c> は知らない)。
/// 印章の部品が無いレイアウト(Demo・前の HUD)では Bind が null を返し、何もしない。
/// </para>
/// </summary>
public sealed class EndTurnSeal
{
	private const string LitClass = "seal__play--lit";
	// 輪の回る速さ(度 / 秒)。押せる合図なので、目で追えるくらいにゆっくり
	private const float DegreesPerSecond = 12f;
	private const long FrameMs = 16;

	private readonly Button _button;
	private readonly VisualElement _ring;
	private readonly VisualElement[] _plays;
	private float _angle;

	private EndTurnSeal(Button button, VisualElement ring, VisualElement[] plays)
	{
		_button = button;
		_ring = ring;
		_plays = plays;
		_button.schedule.Execute(Spin).Every(FrameMs);
	}

	public static EndTurnSeal Bind(VisualElement root)
	{
		var button = root != null ? root.Q<Button>("_endTurnButton") : null;
		var ring = button != null ? button.Q<VisualElement>("_endTurnRing") : null;
		if (ring == null) { return null; }   // 前のボタン(文字だけ)のレイアウト

		var plays = new[]
		{
			button.Q<VisualElement>("_endTurnPlay1"),
			button.Q<VisualElement>("_endTurnPlay2"),
			button.Q<VisualElement>("_endTurnPlay3"),
		};
		foreach (var play in plays)
		{
			if (play == null)
			{
				Debug.LogError("EndTurnSeal: _endTurnPlay1〜3 のどれかが無い。");
				return null;
			}
		}
		return new EndTurnSeal(button, ring, plays);
	}

	/// <param name="cardPlaysLeft">今の手番の側が、このターンにまだ出せるカードの数(Core の値)。</param>
	/// <param name="playerTurn">自分の手番か。相手の手番では全部消す。</param>
	public void Render(int cardPlaysLeft, bool playerTurn)
	{
		for (int i = 0; i < _plays.Length; i++)
		{
			_plays[i].EnableInClassList(LitClass, playerTurn && i < cardPlaysLeft);
		}
	}

	/// <summary>押せる間だけ輪を回す。止めた角度から続ける(押せるたびに頭へ戻さない)。</summary>
	private void Spin()
	{
		if (!_button.enabledInHierarchy) { return; }
		_angle = (_angle + DegreesPerSecond * Time.unscaledDeltaTime) % 360f;
		_ring.style.rotate = new Rotate(new Angle(_angle, AngleUnit.Degree));
	}
}
