using System;
using System.Diagnostics;

namespace BattleLogic_sandbox.Runner
{
    /// <summary>
    /// sandbox を **「通常以下」の優先度**で動かす(2026-11-13)。
    ///
    /// 動機: `--jobs` で並列に回すと CPU が 100% に張り付き、同じ PC で他の作業ができなくなる。
    /// 優先度を下げておけば、空いている CPU は全部使い、人の操作が来たときはそちらが先に回る。
    /// Windows では子プロセスは親の「通常以下」を引き継ぐので、`--arena --jobs` の子もそのまま低くなる。
    ///
    /// 計算の中身は変わらない(選んだ手・勝率・指紋は同じ)。変わるのは、他の作業と重なったときの所要だけ。
    /// 時間を測る計測(`--cpu-profile` など)で他の作業の影響を避けたいときは `--normal-priority` を付ける。
    /// </summary>
    internal static class HostPriority
    {
        public const string NormalFlag = "--normal-priority";
        private const string NormalEnv = "SANDBOX_NORMAL_PRIORITY";

        /// <summary>優先度を下げ、<see cref="NormalFlag"/> を抜いた引数を返す(CPU 名の並びに混ざらないように)。</summary>
        public static string[] Apply(string[] args)
        {
            if (Array.IndexOf(args, NormalFlag) >= 0)
            {
                // --arena --jobs の子プロセスにも伝える(子は環境変数を引き継ぐ)
                Environment.SetEnvironmentVariable(NormalEnv, "1");
                return Array.FindAll(args, a => a != NormalFlag);
            }
            if (Environment.GetEnvironmentVariable(NormalEnv) == "1") { return args; }
            Lower();
            return args;
        }

        private static void Lower()
        {
            try
            {
                using var self = Process.GetCurrentProcess();
                if (self.PriorityClass == ProcessPriorityClass.Normal
                    || self.PriorityClass == ProcessPriorityClass.AboveNormal
                    || self.PriorityClass == ProcessPriorityClass.High)
                {
                    self.PriorityClass = ProcessPriorityClass.BelowNormal;
                }
            }
            catch (Exception)
            {
                // 権限や OS の都合で変えられなくても、計測そのものは続ける
            }
        }
    }
}
