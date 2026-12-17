using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// HP バー1本ぶん。**塗りを横に伸ばさず、表示する範囲を切り取る**。
/// 素材の端が丸いので、横倍率を変えると端が歪む(→ CardDepth_HPBar_v001 の README)。
///
/// <para>
/// <b>MonoBehaviour ではない。</b>uxml の中の1要素に紐づくだけなので、
/// シーンに置くものを増やさない。作るのは <see cref="Bind"/> で、持ち主は BattleHud。
/// </para>
/// <para>
/// <b>BattleView を知らない。</b>値は呼ぶ側が渡す。
/// そうしておくと、自分/相手のどちらにも同じ部品が使える。
/// </para>
/// </summary>
public sealed class HpBar
{
	// 素材のキャンバスは 325x60 で、塗りの領域は x=3〜322(319px)。
	// **素材側の実寸なので、ここを勝手に変えないこと。**
	// 短いバー(260・HpBar.uss の hpbar--260)にもこの値のまま使う。式は比率なので、ずれは 1px 未満
	private const float CanvasWidth = 325f;
	private const float FillLeft = 3f;
	private const float FillWidth = 319f;

	private readonly VisualElement _clip;
	private readonly VisualElement _fill;
	private readonly Label _text;
	private readonly Label _popup;   // HP の変化量。uxml に無ければ null(そのときは出さないだけ)

	private HpBar(VisualElement clip, VisualElement fill, Label text, Label popup)
	{
		_clip = clip;
		_fill = fill;
		_text = text;
		_popup = popup;
	}

	/// <summary>
	/// uxml の中から1本ぶんを取り出す。見つからなければ null を返す(呼ぶ側は握り潰さないこと)。
	/// </summary>
	/// <param name="root">探し始める場所。ふつうは UIDocument の rootVisualElement</param>
	/// <param name="containerName">バー1本ぶんを包んでいる要素の名前</param>
	/// <param name="fillFromRight">相手側のバー。右端を起点にして減る</param>
	/// <param name="popupBelow">変化量をバーの下(左寄せ)に出す(相手側)。false なら上に出す(自分側)</param>
	public static HpBar Bind(VisualElement root, string containerName, bool fillFromRight, bool popupBelow)
	{
		var container = root != null ? root.Q<VisualElement>(containerName) : null;
		if (container == null)
		{
			Debug.LogError($"HpBar: '{containerName}' が見つかりません。");
			return null;
		}

		// 名前は container の中だけで探す。
		// **2本置くと HpBarRoot / Clip / Fill が重複する**ので、根から探してはいけない。
		var clip = container.Q<VisualElement>("Clip");
		var fill = container.Q<VisualElement>("Fill");
		var text = container.Q<Label>("Text");

		if (clip == null || fill == null || text == null)
		{
			Debug.LogError($"HpBar: '{containerName}' の中に Clip / Fill / Text が揃っていません。");
			return null;
		}

		// 右起点は素材を作り分けず、**寄せる向きだけ**変える。
		if (fillFromRight)
		{
			clip.style.left = new StyleLength(StyleKeyword.Auto);
			clip.style.right = 0f;
			fill.style.left = new StyleLength(StyleKeyword.Auto);
			fill.style.right = 0f;
		}

		var popup = container.Q<Label>("Popup");
		if (popup != null)
		{
			popup.AddToClassList(popupBelow ? "hpbar__popup--below-left" : "hpbar__popup--above");
		}

		return new HpBar(clip, fill, text, popup);
	}

	/// <summary>
	/// 変化量を出す(大きさ0から。呼ぶ側が SetPopupScale で膨らませる)。
	/// **量は呼ぶ側が渡す。**ここは受け取った数字を「−5」「+3」にするだけ。
	/// </summary>
	public void ShowPopup(int amount, bool heal)
	{
		if (_popup == null) { return; }
		_popup.text = heal ? $"+{amount}" : $"−{amount}";
		_popup.EnableInClassList("hpbar__popup--heal", heal);
		SetPopupScale(0f);
		SetPopupOpacity(1f);
		_popup.style.display = DisplayStyle.Flex;
	}

	public void SetPopupScale(float s)
	{
		if (_popup == null) { return; }
		_popup.style.scale = new Scale(new Vector3(s, s, 1));
	}

	public void SetPopupOpacity(float a)
	{
		if (_popup == null) { return; }
		_popup.style.opacity = a;
	}

	public void HidePopup()
	{
		if (_popup == null) { return; }
		_popup.style.display = DisplayStyle.None;
	}

	/// <summary>
	/// 現在値を反映する。滑らかに動くかどうかは uxml 側の transition が決める。
	/// </summary>
	public void Render(int hp, int maxHp)
	{
		float ratio = maxHp <= 0 ? 0f : Mathf.Clamp01(hp / (float)maxHp);

		// 0 でも起点側の 3px(丸い端)が残るので、塗りごと消す。
		_fill.style.display = ratio <= 0f ? DisplayStyle.None : DisplayStyle.Flex;

		// **% で入れる。**実寸を何倍で置いても式が変わらない。
		float percent = (FillLeft + FillWidth * ratio) / CanvasWidth * 100f;
		_clip.style.width = new StyleLength(Length.Percent(percent));

		_text.text = $"{hp}/{maxHp}";
	}
}
