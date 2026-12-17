using System;
using UnityEngine;

    /// <summary>Pure display: follows the value already interpolated by DepthEnvironment.</summary>
    [ExecuteAlways]
    public sealed class TempleDepthVisuals : MonoBehaviour
    {
        [Serializable]
        public struct Pose
        {
            public Vector3 position;
            public Vector3 euler;
            [Range(0, 1)] public float visibility;
            [Range(0, 1)] public float atmosphere;
        }

        [Serializable]
        public sealed class Piece
        {
            public Transform target;
            public Renderer[] renderers;
            public Pose[] poses = new Pose[4];   // 深度の数だけ([0] = 深度1)。4 は今の最大深度の既定値
            public float phase;
            public float drift = 0.045f;
        }

        [SerializeField] private Renderer _shell;
        [SerializeField] private Color _tint = new Color(0.15f, 0.09f, 0.48f, 1);
        [SerializeField] private Piece[] _pieces = Array.Empty<Piece>();

        // ぷかぷか(2026-11-02・本人「柱と岩もぷかぷか浮いている感じに」)。下の漂い(周期 20 秒ほど・幅は drift)は
        // ゆっくりすぎて止まって見えたので、それとは別に数秒の上下を重ねる。幅は drift の倍数なので、手前ほど大きく揺れる
        // (drift は手前 0.05 / 奥 0.035。組み立てツールが決める)。深度の石・クレスト(Bobbing)より遅く大きくして、重さを出す。
        // **同じ柱の部品(土台・胴・柱頭)は一緒に揺らす。**深度1では組み上がっているので、別々に揺らすと継ぎ目が食い込む。
        // 同じ柱かどうかは深度1の姿勢の水平位置(x・z)が同じかで見る(組み立てツールが柱ごとに同じ x・z に積んでいる)。
        // 傾けないのも同じ理由(部品ごとの軸で回ると継ぎ目がずれる)
        [Header("ぷかぷか")]
        [Tooltip("上下の幅 = drift × これ(ワールド)")]
        [SerializeField] private float _bobScale = 3f;
        [Tooltip("上下の周期(秒)。柱 / 岩ごとに ±15% ずらす")]
        [SerializeField] private float _bobPeriod = 5.5f;

        private MaterialPropertyBlock _shellBlock;
        private MaterialPropertyBlock _stoneBlock;
        private static readonly int DepthId = Shader.PropertyToID("_Depth");
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private static readonly int VisibilityId = Shader.PropertyToID("_Visibility");
        private static readonly int AtmosphereId = Shader.PropertyToID("_Atmosphere");

        public float VisualDepth { get; private set; }
        public Piece[] Pieces => _pieces;

        public void Configure(Renderer shell, Color tint, Piece[] pieces)
        {
            _shell = shell;
            _tint = tint;
            _pieces = pieces ?? Array.Empty<Piece>();
            Refresh();
        }

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (_shell == null) return;
            _shellBlock ??= new MaterialPropertyBlock();
            _stoneBlock ??= new MaterialPropertyBlock();
            _shell.GetPropertyBlock(_shellBlock);
            VisualDepth = Mathf.Clamp01(_shellBlock.GetFloat(DepthId));
            float time = Application.isPlaying ? Time.time : 0f;

            foreach (Piece piece in _pieces)
            {
                // 姿勢は深度の数だけ([0] = 深度1)。殻の _Depth(0..1)を姿勢の並びに割り当てる。
                // 以前は 4 つ固定だった(深度6版に合わせて 2026-10-31 に数を問わない形にした)
                if (piece == null || piece.target == null || piece.poses == null || piece.poses.Length < 2) continue;
                int last = piece.poses.Length - 1;
                float stage = VisualDepth * last;
                int from = Mathf.Min(last - 1, Mathf.FloorToInt(stage));
                float t = stage - from;
                Pose a = piece.poses[from];
                Pose b = piece.poses[from + 1];
                Vector3 position = Vector3.Lerp(a.position, b.position, t);
                Quaternion rotation = Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), t);
                if (Application.isPlaying)
                {
                    position += new Vector3(Mathf.Sin(time * 0.22f + piece.phase) * 0.4f,
                        Mathf.Sin(time * 0.31f + piece.phase), Mathf.Cos(time * 0.17f + piece.phase) * 0.25f)
                        * piece.drift * (1f + VisualDepth);
                    rotation *= Quaternion.Euler(0, Mathf.Sin(time * 0.16f + piece.phase) * 0.8f, 0);

                    // 位相と周期は柱 / 岩ごとに決める(並んだ物が揃って上下しないように・同じ柱の部品は揃うように)
                    Vector3 home = piece.poses[0].position;
                    float key = home.x * 1.7f + home.z * 0.9f;
                    float period = _bobPeriod * (0.85f + 0.3f * Mathf.Repeat(key * 0.618f, 1f));
                    float wave = time * Mathf.PI * 2f / Mathf.Max(0.1f, period) + key;
                    position.y += Mathf.Sin(wave) * piece.drift * _bobScale;
                }
                piece.target.localPosition = position;
                piece.target.localRotation = rotation;
                if (piece.renderers == null) continue;
                foreach (Renderer renderer in piece.renderers)
                {
                    if (renderer == null) continue;
                    renderer.GetPropertyBlock(_stoneBlock);
                    _stoneBlock.SetFloat(DepthId, VisualDepth);
                    _stoneBlock.SetColor(TintId, _tint);
                    _stoneBlock.SetFloat(VisibilityId, Mathf.Lerp(a.visibility, b.visibility, t));
                    _stoneBlock.SetFloat(AtmosphereId, Mathf.Lerp(a.atmosphere, b.atmosphere, t));
                    renderer.SetPropertyBlock(_stoneBlock);
                }
            }
        }
    }
