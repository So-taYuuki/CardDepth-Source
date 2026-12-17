using UnityEngine;

/// <summary>
/// 相手キャラクター(No.8 v005)の浮いた爪の手(`claw_hand.L/R`)を、アニメーションの上からゆっくり上下に揺らす(2026-10-31)。
///
/// <para>
/// **Animator が書いた後(LateUpdate)に、ずれを足すだけ。**ステートも Animator も触らないので、
/// 体の動き(配布物の No8CombatAnimationPlayer)や表情(No8FaceExpression)とはぶつからない。
/// 手が持っている演出用のカードも子なので一緒に揺れる(カードを放つ位置は揺れを含んだ位置で写し取られる)。
/// </para>
/// <para>
/// クリップが爪の手の位置を書かない場合、前のコマで足したずれが残って積み重なる。
/// だから「前のコマに書いた値のままなら、Animator は書いていない」と見て、元の位置へ戻してから足す。
/// </para>
/// </summary>
public sealed class No8ClawFloat : MonoBehaviour
{
    private static readonly string[] ClawNames = { "claw_hand.L", "claw_hand.R" };

    [Tooltip("上下の揺れの幅(メートル・片側)")]
    [SerializeField] private float _amplitude = 0.015f;

    [Tooltip("上下の1往復の秒数")]
    [SerializeField] private float _period = 2.6f;

    [Tooltip("横の揺れの幅(上下に対する割合)。周期は上下の 1.7 倍でずらす")]
    [Range(0f, 1f)]
    [SerializeField] private float _sideRatio = 0.35f;

    [Tooltip("前後の軸まわりの傾き(度・片側)")]
    [SerializeField] private float _rollDegrees = 3f;

    [Tooltip("左右の手の位相のずれ(周期に対する割合)。0 だと左右がそろって動く")]
    [Range(0f, 1f)]
    [SerializeField] private float _phaseOffset = 0.35f;

    private Transform[] _claws;
    private Vector3[] _basePosition;
    private Quaternion[] _baseRotation;
    private Vector3[] _written;
    private Quaternion[] _writtenRotation;
    private Animator _animator;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        _claws = new Transform[ClawNames.Length];
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            for (int i = 0; i < ClawNames.Length; i++) { if (t.name == ClawNames[i]) { _claws[i] = t; } }
        }
        for (int i = 0; i < ClawNames.Length; i++)
        {
            if (_claws[i] == null) { Debug.LogWarning($"No8ClawFloat: {ClawNames[i]} が見つからない。その手は揺らさない。", this); }
        }
        _basePosition = new Vector3[_claws.Length];
        _baseRotation = new Quaternion[_claws.Length];
        _written = new Vector3[_claws.Length];
        _writtenRotation = new Quaternion[_claws.Length];
        for (int i = 0; i < _claws.Length; i++)
        {
            if (_claws[i] == null) { continue; }
            _written[i] = _basePosition[i] = _claws[i].localPosition;
            _writtenRotation[i] = _baseRotation[i] = _claws[i].localRotation;
        }
    }

    private void LateUpdate()
    {
        // 顎・こめかみへの接触位置は思考クリップが決める。浮遊の加算で衣服へ押し込まない。
        if (_animator != null && _animator.GetCurrentAnimatorStateInfo(0).IsTag("Thinking")) { return; }
        if (_period <= 0f) { return; }
        float t = Time.time / _period * Mathf.PI * 2f;

        for (int i = 0; i < _claws.Length; i++)
        {
            var claw = _claws[i];
            if (claw == null) { continue; }

            // Animator が書いていれば今の値が元、書いていなければ前の元のまま
            if (claw.localPosition != _written[i]) { _basePosition[i] = claw.localPosition; }
            if (claw.localRotation != _writtenRotation[i]) { _baseRotation[i] = claw.localRotation; }

            float phase = t + i * _phaseOffset * Mathf.PI * 2f;
            Vector3 world = Vector3.up * (Mathf.Sin(phase) * _amplitude)
                          + transform.right * (Mathf.Sin(phase / 1.7f) * _amplitude * _sideRatio);
            var parent = claw.parent;
            Vector3 local = parent != null ? parent.InverseTransformVector(world) : world;
            Quaternion roll = Quaternion.AngleAxis(Mathf.Sin(phase + 0.8f) * _rollDegrees, Vector3.forward);

            claw.localPosition = _basePosition[i] + local;
            claw.localRotation = _baseRotation[i] * roll;
            _written[i] = claw.localPosition;
            _writtenRotation[i] = claw.localRotation;
        }
    }
}
