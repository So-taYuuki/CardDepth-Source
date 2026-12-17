using UnityEngine;

/// <summary>
/// 仮置き(箱・球)の材質を作る。**本番の見た目ではない。**石とクレストの造形と光り方は本人が決める。
///
/// URP の Lit が見つかればそれで、無ければ Unity の既定の材質の複製で作る。色は面の色と光る色の2つだけ。
/// </summary>
public static class BlockoutMaterial
{
	private const string LitShader = "Universal Render Pipeline/Lit";

	public static Material Create(Color baseColor, Color emission)
	{
		var shader = Shader.Find(LitShader);
		var material = shader != null ? new Material(shader) : new Material(Shader.Find("Standard"));
		Set(material, baseColor, emission);
		return material;
	}

	public static void Set(Material material, Color baseColor, Color emission)
	{
		if (material == null) { return; }
		material.SetColor("_BaseColor", baseColor);
		material.SetColor("_Color", baseColor);
		material.SetFloat("_Smoothness", 0.25f);

		bool glows = emission.maxColorComponent > 0.001f;
		if (glows) { material.EnableKeyword("_EMISSION"); } else { material.DisableKeyword("_EMISSION"); }
		material.SetColor("_EmissionColor", emission);
	}
}
