using UnityEngine;

/// <summary>
/// ぷかぷか浮く。**置かれた位置を中心に、上下にゆっくり揺れるだけ。**
///
/// <para>
/// 中心は <see cref="SetRest"/> で決める(置き直すときも同じ口)。揺れの位相は物ごとにずらして、
/// 並んだ物が一斉に上下しないようにする。深度の石・継続効果のクレストが使う(2026-11-01・本人「どっちもぷかぷか」)。
/// </para>
/// </summary>
public sealed class Bobbing : MonoBehaviour
{
	[SerializeField] private float _amplitude = 0.012f;
	[SerializeField] private float _period = 3.2f;
	[SerializeField] private float _tiltDegrees = 1.5f;

	private Vector3 _restPosition;
	private Quaternion _restRotation;
	private float _phase;
	private bool _hasRest;

	/// <summary>揺れの中心を決める。位相は 0〜1(周期に対する割合)。</summary>
	public void SetRest(Vector3 position, Quaternion rotation, float phase)
	{
		_restPosition = position;
		_restRotation = rotation;
		_phase = phase;
		_hasRest = true;
		Apply(Time.time);
	}

	public void Configure(float amplitude, float period, float tiltDegrees)
	{
		_amplitude = amplitude;
		_period = Mathf.Max(0.1f, period);
		_tiltDegrees = tiltDegrees;
	}

	private void Update()
	{
		if (!_hasRest) { return; }
		Apply(Time.time);
	}

	private void Apply(float time)
	{
		float t = (time / _period + _phase) * Mathf.PI * 2f;
		transform.position = _restPosition + Vector3.up * (Mathf.Sin(t) * _amplitude);
		// 傾きは上下と少しずらす(同じ波だと機械的に見える)
		transform.rotation = _restRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f + 1.3f) * _tiltDegrees);
	}
}
