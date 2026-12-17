using UnityEditor;

/// <summary>
/// エディタの Play で「WebGL でのキャラの見た目」(lilToon の代わりのトゥーン)を試すための切り替え。
/// 入にすると、次の Play から <see cref="WebToonFallback"/> が lilToon の材質を強制的に付け替える。
/// 資産は書き換えない(Play を抜けると元に戻る)。経緯 → Unity接続メモ §12
/// </summary>
static class WebToonPreviewMenu
{
    const string MenuPath = "CardDepth/Web/WebGL のキャラの見た目を Play で試す";

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        bool next = !EditorPrefs.GetBool(WebToonFallback.ForcePrefKey, false);
        EditorPrefs.SetBool(WebToonFallback.ForcePrefKey, next);
    }

    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, EditorPrefs.GetBool(WebToonFallback.ForcePrefKey, false));
        return true;
    }
}
