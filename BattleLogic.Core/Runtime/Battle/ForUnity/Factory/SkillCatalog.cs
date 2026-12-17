using System.Collections.Generic;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.Rule.Skill;
using BattleLogic.Core.Cards.Effects.EffectCondition;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
namespace BattleLogic.Core.Battle.ForUnity.Factory
{
    internal class SkillCatalog
    {
        public SkillDefinition CreateDebugAttack001()
        {
            return new SkillDefinition(
                new SkillId(1),
                "5Damage",
                5,
                new List<EffectDefinition>
                {
                    new DealHpValueEffectDefinition(
                        new HpChangeAmount(5), 
                        ActorType.Opponent, 
                        HpChangeSource.Skill,
                        HpChangeKind.Damage,
                        new List<IEffectCondition>{},
                        HpChangeAmountSource.Definition)
                });
        }

        public SkillDefinition CreateDebugDepth002()
        {
            return new SkillDefinition(
                new SkillId(2),
                "MoveDepth",
                6,
                new List<EffectDefinition>
                {
                    new DepthShiftEffectDefinition(
                        DepthChangeSource.Skill,
                        new DepthShiftStep(
                            1,
                            DepthDirection.Dive),
                        new List<IEffectCondition>{})
                });
        }

        public SkillDefinition CreateDebugDraw003()
        {
            return new SkillDefinition(
                new SkillId(3),
                "DrawCards",
                6,
                new List<EffectDefinition>
                {
                    new DrawEffectDefinition(
                        new Draw(2),
                        ActorType.Self,
                        DrawSource.Skill,
                        new List<PostProcessEffect>{},
                        new List<IEffectCondition>{})
                });
        }
    }
}
