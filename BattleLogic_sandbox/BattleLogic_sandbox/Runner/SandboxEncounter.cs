using System;
using System.Collections.Generic;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>
    /// sandbox のどのモードも使うエンカウント。既定は今の深度4の <c>debug_001</c>。
    ///
    /// <c>--encounter &lt;id&gt;</c> で差し替える(深度6版のエンカウントを Core に足したとき用 → 完成チェックリスト E3)。
    /// 以前は各ランナー / ベンチが "debug_001" を直書きしていたので、ここ1箇所に寄せた。
    /// 既定のまま回せば、出力は寄せる前と1文字も変わらない(Baselines/ の照合で確かめる)。
    /// </summary>
    internal static class SandboxEncounter
    {
        public const string Flag = "--encounter";
        public const string DefaultId = "debug_001";

        public static string Id { get; private set; } = DefaultId;

        /// <summary>
        /// args から「--encounter id」を取り除き、Id に入れる。ほかのフラグの位置引数を
        /// 読み違えないよう、Main の頭で1回だけ呼ぶ。
        /// </summary>
        public static string[] Consume(string[] args)
        {
            int at = Array.IndexOf(args, Flag);
            if (at < 0) { return args; }
            if (at + 1 >= args.Length || args[at + 1].StartsWith("--"))
            {
                throw new ArgumentException($"{Flag} の後にエンカウントの ID が要る");
            }

            Id = args[at + 1];
            var rest = new List<string>(args);
            rest.RemoveRange(at, 2);
            return rest.ToArray();
        }

        /// <summary>--arena --jobs の子プロセスに同じエンカウントを渡すための引数。既定なら何も足さない。</summary>
        public static IEnumerable<string> ArgsForChild()
        {
            if (Id == DefaultId) { yield break; }
            yield return Flag;
            yield return Id;
        }
    }
}
