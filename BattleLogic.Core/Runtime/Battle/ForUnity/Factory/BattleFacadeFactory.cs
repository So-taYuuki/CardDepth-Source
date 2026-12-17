using System;
using System.Collections.Generic;
using BattleLogic.Core.Actor;
using BattleLogic.Core.Battle;
using BattleLogic.Core.Cards;
using BattleLogic.Core.Cards.Effects;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Cards.Effects.ActiveEffect.ActionFilter;
using BattleLogic.Core.CardUse;
using BattleLogic.Core.CardUse.ValueObjects;
using BattleLogic.Core.CardUse.EffectProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.ActiveEffectProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.HpChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DepthChangeProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DepthShiftProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DestinationProcessing;
using BattleLogic.Core.CardUse.EffectProcessing.DrawProcessing;
using BattleLogic.Core.CPU;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Rule;
using BattleLogic.Core.Rule.Skill;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Battle.Turn;
using BattleLogic.Core.Battle.ForUnity.Factory;
using BattleLogic.Core.Battle.ForUnity.Factory.CardFactory;
using BattleLogic.Core.Cards.Effects.EffectCondition;

using BattleLogic.Core.Cards.Effects.DealHp;
using BattleLogic.Core.Cards.Effects.DealDepth;
using BattleLogic.Core.Cards.Effects.CardMoveEffect;
using BattleLogic.Core.Cards.Effects.TargetChange;
using BattleLogic.Core.Cards.Effects.EffectCondition.ActiveEffectCondition;
using BattleLogic.Core.CardUse.EffectProcessing.DiscardProcessing;
using BattleLogic.Core.Battle.Turn.RequestAnswer;
using BattleLogic.Core.CardUse.EffectProcessing.DepthMoveChoiceProcessing;
using BattleLogic.Core.Runtime.Battle.Turn.LegalAction;
using BattleLogic.Core.Runtime.Cards.Effects.PostEffect;
using BattleLogic.Core.Runtime.Rule;
using BattleLogic.Core.Runtime.Rule.Skill.SkillUse;
using BattleLogic.Core.Runtime.Depth;
using BattleLogic.Core.Runtime.Depth.DepthReach;
using BattleLogic.Core.Runtime.Battle;
using BattleLogic.Core.Runtime.Battle.Turn.TurnActionCount;
using BattleLogic.Core.Runtime.CardUse;
using System.Linq;
using BattleLogic.Core.Runtime.CardUse.EffectProcessing.ClaimMarkProcessing;

namespace BattleLogic.Core.Battle.ForUnity.Factory
{
    public sealed class BattleFacadeFactory
    {
        private readonly CardInstanceIdMaker _idMaker 
            = new CardInstanceIdMaker();

        public BattleFacade Create(
            BattleStartRequest battleStartRequest)
        {
            var encounter = CreateEncounterDefinition(battleStartRequest);
            var battleState = CreateBattleState(encounter, battleStartRequest);
            var turnFlow = CreateTurnFlow(encounter, battleState); 
            return new BattleFacade(battleState, turnFlow, BattlePhase.TurnStart, encounter.DepthRules);
        }

        private EncounterDefinition CreateEncounterDefinition(
            BattleStartRequest request)
        {
            switch (request.EncounterId)
            {
                case "debug_001":
                    return CreateDebug001(request.SeedValue);
                case "depth6_001":
                    return CreateDepth6_001(request.SeedValue);
                case "depth3_001":
                    return CreateDepth3_001(request.SeedValue);
                default:
                    throw new ArgumentException($"Unknown Id:{request.EncounterId}");
            }
        }

        private EncounterDefinition CreateDebug001(ulong seedValue)
        {
            //CreateFieldTop
            var fieldCardDefinition = new CardDefinition(
                new CardNumber(1),
                "Hello World!",
                new List<EffectDefinition>{},
                CardDestination.Field);
            var fieldCardInstance = new CardInstance(
                fieldCardDefinition,
                new CardPlace(PlaceOfName.Field),
                _idMaker.Create());

            //CreateDepthRules
            var depthFactory = new DepthRuleSetsFactory();
            var depthRules = depthFactory.CreateDepthRuleSets001();

            //EnemySkillId
            var enemySkillId = "debug_skill001";

            return new EncounterDefinition(
                new TargetNumber(1),
                new DepthLevel(1),
                fieldCardInstance,
                depthRules,
                enemySkillId,
                "deck_001",
                new HandLimit(15),
                new ActionCountDefinition(3),
                1);
        }

        /// <summary>
        /// debug_001 の深度3版。Web 版のステージ1(易しい入口)用(2026-12-01・本人の「任せる」で Claude)。
        /// debug_001 との違いは2つだけ: 深度ルールが最大深度3(4の3倍なし)/ デッキの DeBind(4) が DeBind(3)。
        /// </summary>
        private EncounterDefinition CreateDepth3_001(ulong seedValue)
        {
            //CreateFieldTop
            var fieldCardDefinition = new CardDefinition(
                new CardNumber(1),
                "Hello World!",
                new List<EffectDefinition> { },
                CardDestination.Field);
            var fieldCardInstance = new CardInstance(
                fieldCardDefinition,
                new CardPlace(PlaceOfName.Field),
                _idMaker.Create());

            //CreateDepthRules
            var depthFactory = new DepthRuleSetsFactory();
            var depthRules = depthFactory.CreateDepthRuleSets001Depth3();

            //EnemySkillId
            var enemySkillId = "debug_skill001";

            return new EncounterDefinition(
                new TargetNumber(1),
                new DepthLevel(1),
                fieldCardInstance,
                depthRules,
                enemySkillId,
                "deck_depth3_001",
                new HandLimit(15),
                new ActionCountDefinition(3),
                1);
        }

        private EncounterDefinition CreateDepth6_001(ulong seedValue)
        {
            //CreateFieldTop
            var fieldCardDefinition = new CardDefinition(
                new CardNumber(1),
                "Hello World!",
                new List<EffectDefinition> { },
                CardDestination.Field);
            var fieldCardInstance = new CardInstance(
                fieldCardDefinition,
                new CardPlace(PlaceOfName.Field),
                _idMaker.Create());

            //CreateDepthRules
            var depthFactory = new DepthRuleSetsFactory();
            var depthRules = depthFactory.CreateDepthRuleSets002();

            //EnemySkillId
            var enemySkillId = "debug_skill001";

            return new EncounterDefinition(
                new TargetNumber(1),
                new DepthLevel(1),
                fieldCardInstance,
                depthRules,
                enemySkillId,
                "deck_depth6_001",
                new HandLimit(15),
                new ActionCountDefinition(3),
                1);
        }

        private BattleState CreateBattleState(
            EncounterDefinition definition,
            BattleStartRequest request)
        {
            // 乱数はここで作って BattleState に持たせる。初期シャッフルもこの乱数で回す。
            var battleContext = new BattleContext(request.SeedValue);

            var deckFactory = new DeckFactory(new CardInstanceFactory(_idMaker));
            var deck = deckFactory.CreateDeck(definition.DeckId, battleContext);

            var skillCatalog = new SkillCatalog();
            var skillFactory = new SkillFactory(skillCatalog);

            var playerSkill = skillFactory.Create(request.PlayerSkillId);
            var playerState = new ActorState(
                new ActorDefinition(100, BattleActor.Player),
                new List<CardInstance>(),
                playerSkill);
            var enemySkill = skillFactory.Create(definition.EnemySkillId);
            var enemyState = new ActorState(
                new ActorDefinition(100, BattleActor.Enemy),
                new List<CardInstance>(),
                enemySkill);

            
            return new BattleState(
                definition.InitialDepth,
                definition.BaseTarget,
                new FieldCards(new List<CardInstance>{definition.InitialFieldTop}),
                deck,
                playerState,
                enemyState,
                new List<ActiveEffectInstance>{},
                BattleActor.Player,
                new DepthReachState(definition.DepthRules.MaxDepthLevel()),
                new BreakThroughState(definition.DepthRules.MaxDepthLevel()),
                battleContext,
                new ActionCount(definition.ActionCountLimit),
                new DepthDominionState(0, 0));
        }

        private TurnFlow CreateTurnFlow(
            EncounterDefinition encounterDefinition,
            BattleState battleState)
        {
            var establishment = new EstablishmentDefault();
            var depthRuleService = new DepthRuleService(encounterDefinition.DepthRules);
            var activeEffectsProvider = new ActiveEffectsProvider();
            var damageEffectModifier = new HpChangeModifierApplier(activeEffectsProvider);
            var damageCalculation = new HpChangeCalculator(depthRuleService, damageEffectModifier);
            var damageService = new HpChangeService(damageCalculation);

            var drawCalculation = new DrawCalculator(depthRuleService);
            var drawService = new DrawService(drawCalculation);
            var discardService = new DiscardService();

            var markProtectionChecker = new MarkProtectionChecker(activeEffectsProvider);
            var depthAscendService = new DepthAscendService(encounterDefinition.DepthRules.MaxDepthLevel(), markProtectionChecker);
            var depthChangeService = new DepthChangeService(depthAscendService);
            var depthShiftService = new DepthShiftService(depthAscendService);
            var addEffectService = new AddActiveEffectService();
            var depthMoveChoiceService = new DepthMoveChoiceService(depthAscendService);
            var claimMarkService = new ClaimMarkService(markProtectionChecker);

            var effectResolver = new EffectResolver(
                damageService,
                drawService,
                depthChangeService,
                encounterDefinition,
                addEffectService,
                depthShiftService,
                discardService,
                depthMoveChoiceService,
                claimMarkService);
            var destinationModifier = new DestinationModifierApplier(activeEffectsProvider);
            var returnPlaceService = new ReturnCardPlaceService(destinationModifier);
            var riderEffectService = new RiderEffectService(depthRuleService, effectResolver);
            var cardUseService = new CardUseService(establishment, effectResolver, returnPlaceService, riderEffectService);
            var skillUseService = new SkillUseService(effectResolver);

            var targetModifierApplier = new TargetEffectModifierApplier(activeEffectsProvider);
            var targetResolutionService = new TargetResolutionService(depthRuleService, targetModifierApplier);


            var activeTriggerService = new ActiveEffectTriggerService(effectResolver);
            var depthTriggerService = new DepthEffectTriggerService(effectResolver, depthRuleService);
            var trackers = encounterDefinition.DepthRules.DepthRules.OfType<ITrackedWinRule>().Select(r => r.CreateTracker()).ToList();
            var endPhaseService = new EndPhaseService(activeTriggerService, depthTriggerService, trackers);
            var turnStartDrawService = new TurnStartDrawService(effectResolver, encounterDefinition.TurnStartDrawCount); 
            var winJudge = new WinJudge(depthRuleService);

            var actionLegal = new ActionLegalityFilterApplier(activeEffectsProvider);
            var legalActionProvider = new LegalActionProvider(establishment, actionLegal);
            var turnService = new TurnService(cardUseService, skillUseService);
            var simpleCpu = new SimpleCpuActionSelector();
            
            DrawDeck(effectResolver, battleState, battleState.PlayerState.Definition);
            DrawDeck(effectResolver, battleState, battleState.EnemyState.Definition);

            return new TurnFlow(
                turnService,
                targetResolutionService,
                endPhaseService,
                legalActionProvider,
                encounterDefinition,
                turnStartDrawService,
                winJudge);
        }
        
        private void DrawDeck(
            EffectResolver effectResolver,
            BattleState battleState,
            ActorDefinition actorDefinition)
        {
            var drawEffect = new DrawEffectDefinition(
                new Draw(7),
                ActorType.Opponent,
                DrawSource.TurnStart,
                new List<PostProcessEffect> {},
                new List<IEffectCondition> {});

            BattleActor target = actorDefinition.Name switch
            {
                BattleActor.Player => BattleActor.SystemForPlayer,
                BattleActor.Enemy => BattleActor.SystemForEnemy,
                _ => throw new NotImplementedException()
            };
            var fieldTop = battleState.FieldCards.ReadTopNumber();
            var result = effectResolver.Resolve(
                drawEffect,
                new EffectResolutionContext(
                    battleState,
                    target,
                    new List<Formation>{},
                    fieldTop,
                    battleState.Depth,
                    new List<ChoiceAnswer>()));
        }
    }
}
