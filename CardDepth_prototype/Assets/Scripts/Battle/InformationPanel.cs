using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// information ボタンで開閉する箱。**開閉だけ**を持つ。
///
/// <para>
/// 中身が何かをこのクラスは知らない。いまは「画面に常時出さないと決めた値」の置き場で、
/// 本番の情報ウィンドウを作るときは uxml 側の中身が変わるだけで済む。
/// </para>
/// <para>
/// <b>MonoBehaviour ではない。</b>HpBar と同じで、uxml の要素に紐づくだけ。
/// </para>
/// </summary>
public sealed class InformationPanel
{
	private readonly VisualElement _panel;
	private bool _isOpen;

	private InformationPanel(VisualElement panel)
	{
		_panel = panel;
	}

	/// <summary>
	/// uxml からボタンと箱を取り出して繋ぐ。見つからなければ null を返す。
	/// </summary>
	public static InformationPanel Bind(VisualElement root, string buttonName, string panelName)
	{
		var button = root != null ? root.Q<Button>(buttonName) : null;
		var panel = root != null ? root.Q<VisualElement>(panelName) : null;

		if (button == null || panel == null)
		{
			Debug.LogError($"InformationPanel: '{buttonName}' か '{panelName}' が見つかりません。");
			return null;
		}

		var created = new InformationPanel(panel);
		button.clicked += created.Toggle;
		created.Apply();            // uxml の初期値に依存しないよう、閉じた状態から始める
		return created;
	}

	public void Toggle()
	{
		_isOpen = !_isOpen;
		Apply();
	}

	private void Apply()
	{
		_panel.style.display = _isOpen ? DisplayStyle.Flex : DisplayStyle.None;
	}
}
