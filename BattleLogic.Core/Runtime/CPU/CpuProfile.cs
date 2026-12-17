using System.Diagnostics;

namespace BattleLogic.Core.CPU
{
    /// <summary>
    /// 探索の1手が**どこに時間を使っているか**の計測(2026-11-11)。sandbox の <c>--cpu-profile</c> だけが入にする。
    ///
    /// 動機: WebGL は CPU の計算で画面が止まる(スレッドが無い)。止まる時間を縮めるために、
    /// 「同じ手のまま速くできる所」があるかを先に測る。
    ///
    /// 測るのは**入れ子にならない葉の操作だけ**(複製・行動・ターンの開始/終了・合法手の展開・
    /// 知識の取り出し・評価)。足し合わせても二重に数えない。合計と1手の全体の差は、探索そのものの手間。
    ///
    /// **切のときは何もしない**(<see cref="Enabled"/> を見て抜けるだけ)。手の選び方には一切関わらない。
    /// static なので、計測は1スレッドで回すこと(Unity は別スレッドで CPU を回すが、Unity からは入にしない)。
    /// </summary>
    internal static class CpuProfile
    {
        public enum Op { Rebuild, Determinize, Clone, Submit, BeginTurn, EndTurn, Expand, Knowledge, Evaluate, Count }

        public static bool Enabled;

        /// <summary>
        /// 確保したバイト数を読む口(任意)。Core は netstandard2.1 で読む API を持たないので、sandbox が渡す。
        /// 葉の操作は入れ子にならないので、始めた時の値は1つ覚えておけば足りる。
        /// </summary>
        public static System.Func<long> AllocatedBytes;

        /// <summary>
        /// 探索が行動を打つ**直前**に、その局面と答えを渡す口(任意・2026-11-12)。sandbox が抜き取って、
        /// 行動の中の内訳(合法手の組み立て・効果の解決…)を後から測るのに使う。
        /// 受け取った側は局面を**複製してから**触ること(探索中の局面を書き換えると手が変わる)。
        /// 計測の外(Start の前)で呼ぶので、他の操作の時間・確保には入らない。
        /// </summary>
        public static System.Action<Battle.ForUnity.BattleFacade, Battle.ForUnity.BattleActionResult> SubmitObserver;

        public static void ObserveSubmit(Battle.ForUnity.BattleFacade facade, Battle.ForUnity.BattleActionResult action)
        {
            if (!Enabled || SubmitObserver == null) { return; }
            SubmitObserver(facade, action);
        }

        private static readonly long[] Ticks = new long[(int)Op.Count];
        private static readonly long[] Calls = new long[(int)Op.Count];
        private static readonly long[] Bytes = new long[(int)Op.Count];
        private static long _bytesAtStart;

        public static long Start()
        {
            if (!Enabled) { return 0; }
            if (AllocatedBytes != null) { _bytesAtStart = AllocatedBytes(); }
            return Stopwatch.GetTimestamp();
        }

        public static void Stop(Op op, long started)
        {
            if (!Enabled) { return; }
            Ticks[(int)op] += Stopwatch.GetTimestamp() - started;
            Calls[(int)op]++;
            if (AllocatedBytes != null) { Bytes[(int)op] += AllocatedBytes() - _bytesAtStart; }
        }

        public static void Reset()
        {
            for (int i = 0; i < Ticks.Length; i++) { Ticks[i] = 0; Calls[i] = 0; Bytes[i] = 0; }
        }

        public static long AllocatedBy(Op op) => Bytes[(int)op];

        public static double Milliseconds(Op op) => Ticks[(int)op] * 1000.0 / Stopwatch.Frequency;

        public static long CallCount(Op op) => Calls[(int)op];
    }
}
