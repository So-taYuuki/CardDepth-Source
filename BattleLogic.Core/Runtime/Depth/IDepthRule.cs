using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Runtime.Depth.TurnEndRule;
using System.Collections.Generic;
using BattleLogic.Core.Cards.Effects.EffectCondition;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.Runtime.Rule.UniqueWin;
using BattleLogic.Core.Runtime.Depth.TurnEndTracker;

namespace BattleLogic.Core.Depth
{
    internal interface IDepthRule
    {
        public DepthLevel RequiredDepth { get; }
    }

    //条件を持つときの口
    internal interface IConditionalDepthRule : IDepthRule
    {
        IReadOnlyList<IEffectCondition> Conditions { get; }
    }

    internal interface IHpChangeModifier : IDepthRule
    {
        public HpChangeDetail ModifyHpChangeValue(HpChangeDetail hpChangeDetail, HpChangeCalculationContext context);
    }

    internal interface IDrawModifier : IDepthRule
    {
        public Draw ModifyDraw(Draw draw, DrawCalculationContext context);
    }

    internal interface IDepthTargetOverrideRule : IDepthRule
    {
        public TargetNumber GetOverrideTarget();
    }
    internal interface IDepthTargetModifier : IDepthRule
    {
        public TargetNumber ModifyTarget();
    }

    //演算を成立扱いに修飾
    internal interface IFormationModifier : IDepthRule
    {
        IReadOnlyList<Formation> ModifyFormation(
            IReadOnlyList<Formation> currentFormations,
            EffectResolutionContext context);
    }

    //追加効果(Rider)の発火回数の修飾
    internal interface IRiderCountModifier : IDepthRule
    {
        int ModifyRiderCount(
            int currentCount,
            EffectResolutionContext context);
    }

    //勝ち方のルールを作成(判定の作成)
    internal interface IDepthWinRule : IDepthRule
    {
        IUniqueWin IsAddJudgeRule();
        
    }
    //数え役が必要な勝ち方がいるもの
    internal interface ITrackedWinRule : IDepthWinRule
    {
        ITurnEndTracker CreateTracker();
    }

    //効果を作成する深度ルール
    internal interface IDepthCreateEffectRule : IDepthRule { }

    //ターンエンド時に効果作成, 作成するなら true, しないなら false を返す
    internal interface ITurnEndCreateEffect : IDepthCreateEffectRule 
    {
        bool TryGetEffect(TurnEndDepthContext ctx, out EffectDefinition effect);
    }
}
