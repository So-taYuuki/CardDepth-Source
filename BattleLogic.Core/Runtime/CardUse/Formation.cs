using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.CardUse
{
    /// <summary>
    /// 場のトップとカードの数字を、<b>どの演算で目標値に一致させたか</b>。
    /// 成立判定(Establishment)が立て、EffectResolutionContext.Operations として
    /// 効果条件(AppliedSum / AppliedSub / AppliedMul)に渡る。
    /// <para>
    /// <b>public。</b>CardPlayedEvent が「どの演算で出したか」を載せるため Unity から見える。
    /// 内部語彙と公開語彙を分けていないので、<b>値を足すと公開面が変わる</b>
    /// (Tools/PublicSurfaceProbe を回すこと)。
    /// </para>
    /// </summary>
    public enum Formation
    {
        Sum,
        Subtraction,
        Multiplication,
    }
}
