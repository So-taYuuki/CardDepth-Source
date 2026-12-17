using BattleLogic.Core.Actor;
using BattleLogic.Core.Cards.Effects.ActiveEffect;
using BattleLogic.Core.Depth;
using BattleLogic.Core.Rule.TargetNumber;
using BattleLogic.Core.Runtime.Battle;
using BattleLogic.Core.Runtime.Battle.Turn.LegalAction;
using BattleLogic.Core.Runtime.Battle.Turn.TurnActionCount;
using BattleLogic.Core.Runtime.Depth.DepthReach;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleLogic.Core.Battle
{
    internal class BattleState{
        private DepthLevel _depth;
        private TargetNumber _currentTargetNumber;
        private FieldCards _fieldCards;
        private int _currentTurn;
        private DeckState _deckState;
        private ActorState _playerState;
        private ActorState _enemyState;
        private List<ActiveEffectInstance> _activeEffects;
        private BattleActor _user;
        private DepthReachState _depthReachState;
        private BattleContext _battleContext;
        private BreakThroughState _breakThroughState;
        private ActionCount _actionCount;
        private DepthDominionState _depthDominionState;
        //ターンのはじめに一度作成してこれをターン中は使いまわす
        private LegalActionProvideResult _currentAction;

        public DepthLevel Depth => _depth;
        public TargetNumber CurrentTargetNumber => _currentTargetNumber;
        public FieldCards FieldCards => _fieldCards;
        public int CurrentTurn => _currentTurn;
        public DeckState DeckState => _deckState;
        public ActorState PlayerState => _playerState;
        public ActorState EnemyState => _enemyState;
        public IReadOnlyList<ActiveEffectInstance> ActiveEffectInstances => _activeEffects;
        public BattleActor User => _user;
        public DepthReachState DepthReachState => _depthReachState;
        public BreakThroughState BreakThroughState => _breakThroughState;
        public ActionCount ActionCount => _actionCount;
        public DepthDominionState DepthDominionState => _depthDominionState;
        public LegalActionProvideResult CurrentAction => _currentAction;

        /// <summary>
        /// どちらかの HP が 0 か。エンドフェイズの効果を途中で打ち切る条件(2026-11-03・C1(b))。
        /// 勝敗そのものは WinJudge が決める。ここは「もう流さない」の判定だけ
        /// </summary>
        public bool HasDefeatedActor => _playerState.CurrentHp <= 0 || _enemyState.CurrentHp <= 0;

        /// <summary>
        /// このバトルの乱数。**局面の一部**なので BattleState が持つ。
        /// EncounterDefinition 側に置くと、複製した局面が本番と乱数を共有してしまう。
        /// </summary>
        public BattleContext BattleContext => _battleContext;

        public BattleState(
            DepthLevel depth, 
            TargetNumber targetNumber, 
            FieldCards fieldCards, 
            DeckState deckState, 
            ActorState playerState,
            ActorState enemyState,
            IEnumerable<ActiveEffectInstance> activeEffects,
            BattleActor user,
            DepthReachState depthReachState,
            BreakThroughState breakThroughState,
            BattleContext battleContext,
            ActionCount actionCount,
            DepthDominionState depthDominionState) {
            _depth = depth;
            _currentTargetNumber = targetNumber;
            _fieldCards = fieldCards;
            _deckState = deckState;
            _currentTurn = 1;
            _playerState = playerState;
            _enemyState = enemyState;
            _activeEffects = activeEffects.ToList();
            _user = user;
            _depthReachState = depthReachState;
            _breakThroughState = breakThroughState;
            _battleContext = battleContext;
            _actionCount = actionCount;
            _depthDominionState = depthDominionState;
        }

        private BattleState(BattleState other)
        {
            // 不変なので参照共有: DepthLevel / TargetNumber  (どれも変更系は新インスタンスを返す)
            _depth = other._depth;
            _currentTargetNumber = other._currentTargetNumber;
            _currentTurn = other._currentTurn;
            _user = other._user;
            _currentAction = other._currentAction;

            // 可変なので複製
            _fieldCards = other._fieldCards.Clone();
            _deckState = other._deckState.Clone();
            _playerState = other._playerState.Clone();
            _enemyState = other._enemyState.Clone();
            _depthReachState = other._depthReachState.Clone();
            _breakThroughState = other._breakThroughState.Clone();
            _battleContext = other._battleContext.Clone();
            _actionCount = other._actionCount.Clone();
            _depthDominionState = other._depthDominionState.Clone();

            _activeEffects = new List<ActiveEffectInstance>(other._activeEffects.Count);
            for (int i = 0; i < other._activeEffects.Count; i++)
            {
                _activeEffects.Add(other._activeEffects[i].Clone());
            }
        }

        /// <summary>
        /// 局面を丸ごと複製する。**探索が「試して戻す」ための手段**。
        ///
        /// 複製後の局面は本番と何も共有しない(乱数も含む)ので、好きなだけ打って捨てられる。
        /// CardInstance / CardDefinition / ActorDefinition / SkillDefinition /
        /// ActiveEffectDefinition はすべて不変なので参照を共有する = コピーするのは
        /// リストの入れ物と数値だけ。
        ///
        /// サービス層は BattleState を引数で受け取る形になっているので、
        /// **複製した state をそのまま既存の TurnFlow に渡せる**(作り直し不要)。
        /// </summary>
        public BattleState Clone() => new BattleState(this);
        public void AdvanceTurn()
        {
            _currentTurn++;
        }

        //Depthを変更するメソッド
        public void ApplyDepth(DepthLevel depth)
        {
            _depth = depth;
        }

        //Targetを変更するメソッド
        public void ApplyTarget(TargetNumber targetNumber)
        {
            _currentTargetNumber = targetNumber;
        }

        //ActiveEffectをBattleState内に蓄積
        public void AddActiveEffect(ActiveEffectInstance effectInstance)
        {
            _activeEffects.Add(effectInstance);
        }


        //ターン内の使用回数を減らすメソッド
        public void ReduceActionCount()
        {
            _actionCount.SubCount();
        }

        //Userの変更
        public void SwitchUser()
        {
            switch (_user)
            {
                case BattleActor.Player:
                    _user = BattleActor.Enemy;
                    break;
                case BattleActor.Enemy:
                    _user = BattleActor.Player;
                    break;
                default:
                    break;
            }
        }
  
        //ActiveEffectなどのターン期限などの更新
        public void UpdateActiveEffect()
        {
            _activeEffects.RemoveAll(effect => effect.EffectLifetime.IsExpired);
        }

        //対応したUserのActoreStateを返す
        public ActorState UserState()
        {
            switch (User)
            {
                case BattleActor.Player:
                    return PlayerState;
                case BattleActor.Enemy:
                    return EnemyState;
                default:
                    throw new NotSupportedException();
            }
        } 

        //踏破の印
        public int GetMarkDifferenceFromOwner()
        {
            var count = _breakThroughState.NotifyLength();
            int playerMarks = 0, enemyMarks = 0;
            for (var i = 3; i < count; i++)
            {
                switch (_breakThroughState.OwnOf(i))
                {
                    case null: break;
                    case BattleActor.Player: playerMarks++; break;
                    case BattleActor.Enemy: enemyMarks++; break;
                    default: break;
                }
            }
            return  User == BattleActor.Player ? playerMarks - enemyMarks 
                : enemyMarks - playerMarks;
        }

        //LegalActionProviderの結果の共有
        public void SetLegalActionResult(LegalActionProvideResult result)
        {
            _currentAction = result;
        }
    }
}
