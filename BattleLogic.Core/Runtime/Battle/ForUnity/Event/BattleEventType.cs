using System;
using System.Collections.Generic;
using System.Text;

namespace BattleLogic.Core.Battle.ForUnity.Event
{
    public enum BattleEventType
    {
        TurnStarted,
        TurnEnded,
        TargetResolved,
        CardPlayed,
        SkillPlayed,
        SkippedEffect,
        DamageApplied,
        DrawApplied,
        DiscardApplied,
        DepthChanged,
        ActiveEffectAdded,
        ActiveEffectApplied,
        ActiveEffectExpired,
        BattleFinished,
        DepthEffect,
        MarkClaimed,
    }
}
