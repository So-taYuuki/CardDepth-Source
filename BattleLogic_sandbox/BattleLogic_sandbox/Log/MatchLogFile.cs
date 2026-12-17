using System.IO;
using System.Text;

namespace BattleLogic_sandbox.Log
{
    /// <summary>
    /// 1試合1ファイル。seed でファイル名が決まるので、集計で見つけた試合を直接開ける。
    /// 同じ seed の再実行では同じ内容になるはずなので、上書きで構わない。
    /// </summary>
    internal static class MatchLogFile
    {
        /// <summary>
        /// 既定の出力先。実行時のカレントは bin 配下なので、相対パスに頼らず
        /// exe の場所を基準にする(引数で明示的に渡せば上書きできる)。
        /// </summary>
        public static string DefaultDirectory
            => Path.Combine(System.AppContext.BaseDirectory, "Log");

        public static StreamWriter Create(string directory, int seed)
        {
            Directory.CreateDirectory(directory);

            // AutoFlush を切ると、例外で落ちた試合の末尾(=一番読みたい所)が消える。
            return new StreamWriter(
                Path.Combine(directory, $"match_{seed}.log"),
                append: false,
                encoding: new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
            {
                AutoFlush = true
            };
        }
    }
}
