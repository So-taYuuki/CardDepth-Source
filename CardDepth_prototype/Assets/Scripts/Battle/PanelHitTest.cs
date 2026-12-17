using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// 画面上の点が UI Toolkit の要素の上にあるか。**窓の中をクリックしても閉じない**ようにするための判定。
///
/// <para>
/// カード効果の窓と継続効果の窓の両方が使う。**罠が2つあるので1箇所に閉じ込めている**(→ Unity接続メモ §3-11):
/// </para>
/// <list type="bullet">
/// <item>⚠ <c>worldBound</c> は**パネル座標**で、画面座標とは別物。パネルのスケールは 1:1 とは限らないので、
/// 必ず <c>ScreenToPanel</c> を通す</item>
/// <item>⚠ Y は実機で反転しているので <c>Screen.height</c> から引く</item>
/// </list>
/// </summary>
public static class PanelHitTest
{
	public static bool Contains(VisualElement element, Vector3 screenPosition)
	{
		var panel = element != null ? element.panel : null;
		if (panel == null) { return false; }

		var point = RuntimePanelUtils.ScreenToPanel(
			panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));

		return element.worldBound.Contains(point);
	}
}
