using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace No8.CombatV005
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class No8CombatAnimationPlayer : MonoBehaviour
    {
        [Serializable] public class EventSignal : UnityEvent<string> { }
        public EventSignal animationEvent = new EventSignal();
        [SerializeField] Renderer[] originalCards, coffee, combatCards, orb;
        [SerializeField, Range(0, 2)] int hpBand;
        static readonly string[] States = {
            "Idle_Empty", "Idle_HP_Mid", "Idle_HP_Low", "Card_Cascade", "Card_SideShuffle", "Coffee_EmptyCycle", "Damage_Empty",
            "Card_Reveal5", "Card_SelectIdle5", "Card_Play_01", "Card_Play_02", "Card_Play_03", "Card_Play_04", "Card_Play_05",
            "Card_Stow5", "Skill_BlackOrb", "Think_Enter", "Think_Loop", "Think_Exit", "Victory", "Defeat",
            "Think_Normal_Enter", "Think_Normal_Loop", "Think_Normal_Exit",
            "Think_Pressured_Enter", "Think_Pressured_Loop", "Think_Pressured_Exit",
            "Think_Confident_Enter", "Think_Confident_Loop", "Think_Confident_Exit",
            DrawState   // Added 2026-10-30 (AllInOne v005): draw from the deck. Returns to the HP-band idle like Damage_Empty.
        };
        const string DrawState = "Draw_Beckon_v002", DrawnCardName = "Performance_Card_01";
        static readonly int HpBandHash = Animator.StringToHash("HpBand");
        readonly Queue<string> pending = new Queue<string>();
        readonly bool[] hiddenCards = new bool[5];
        Animator animator;
        string requestedState, observedState;
        bool terminal;
        public string LastEvent { get; private set; }
        public event Action<string> EventRaised;
        public int HpBand => hpBand;
        public int PendingCount => pending.Count;
        public string CurrentState
        {
            get
            {
                if (!isActiveAndEnabled) return string.Empty;
                if (requestedState != null) return requestedState;
                if (!ReadyAnimator()) return string.Empty;
                var info = animator.GetCurrentAnimatorStateInfo(0);
                foreach (var state in States) if (info.IsName(state)) return state;
                return string.Empty;
            }
        }
        public bool IsCardsOpen => IsFanState(CurrentState);
        public bool IsBusy
        {
            get
            {
                var state = CurrentState;
                if (state.Length == 0 || IsIdle(state) || state == "Card_SelectIdle5") return false;
                if (state == "Victory" || state == "Defeat")
                    return requestedState != null || animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f;
                return true;
            }
        }
        public bool IsInState(string state) => CurrentState == state;
        void Awake() { animator = GetComponent<Animator>(); }
        void OnEnable()
        {
            if (!animator) animator = GetComponent<Animator>();
            terminal = false; pending.Clear(); ResetCards();
            if (ReadyAnimator()) { animator.SetInteger(HpBandHash, hpBand); StartState(BandIdle(hpBand)); }
        }
        void OnDisable()
        {
            pending.Clear(); requestedState = null; observedState = null;
            Visible(originalCards, false); Visible(coffee, false); Visible(combatCards, false); Visible(orb, false);
        }
        bool ReadyAnimator()
        {
            if (!animator) animator = GetComponent<Animator>();
            return animator && animator.runtimeAnimatorController;
        }
        bool CanPlay(string state) => isActiveAndEnabled && ReadyAnimator() && animator.HasState(0, Animator.StringToHash("Base Layer." + state));
        public void SetHpBand(int band)
        {
            if (band < 0 || band > 2) throw new ArgumentOutOfRangeException(nameof(band), "0=high, 1=middle, 2=low");
            hpBand = band;
            if (ReadyAnimator()) animator.SetInteger(HpBandHash, band);
        }
        public bool Play(string state)
        {
            if (string.IsNullOrEmpty(state) || !CanPlay(state)) return false;
            int slot = CardSlot(state);
            if (slot > 0) return PlayCard(slot);
            if (state == "Card_Reveal5") return RevealCards();
            if (state == "Card_Stow5") return StowCards();
            if (state == "Victory" || state == "Defeat") { pending.Clear(); terminal = true; StartState(state); return true; }
            if (terminal) return false;
            if (state == "Damage_Empty") { pending.Clear(); StartState(state); return true; }
            if (IsIdle(state)) { pending.Clear(); SetHpBand(Array.IndexOf(States, state)); StartState(state); return true; }
            if (state.StartsWith("Think_", StringComparison.Ordinal) && state.EndsWith("_Exit", StringComparison.Ordinal) && IsThinkingPose(CurrentState)) { StartState(state); return true; }
            return Request(state);
        }
        /// <summary>
        /// Blend instead of snapping, only between the HP-band idle and a thinking Loop (2026-11-11, WebGL 2nd+ enemy action).
        /// Idle -> Think_*_Loop skips the Enter clip; Think_*_Loop/Enter -> idle skips the Exit clip.
        /// Any other pair returns false so callers fall back to Play.
        /// </summary>
        public bool CrossFade(string state, float seconds)
        {
            if (terminal || string.IsNullOrEmpty(state) || !CanPlay(state)) return false;
            string current = CurrentState;
            bool toLoop = state.StartsWith("Think_", StringComparison.Ordinal) && state.EndsWith("_Loop", StringComparison.Ordinal)
                && IsIdle(current) && pending.Count == 0;
            bool toIdle = IsIdle(state) && IsThinkingPose(current);
            if (!toLoop && !toIdle) return false;
            if (toIdle) { pending.Clear(); SetHpBand(Array.IndexOf(States, state)); }
            requestedState = state;
            SetVisibility(state); animator.CrossFadeInFixedTime(Animator.StringToHash("Base Layer." + state), seconds, 0);
            return true;
        }
        public bool RevealCards()
        {
            if (terminal || !CanPlay("Card_Reveal5")) return false;
            if (CurrentState == "Card_SelectIdle5" || CurrentState == "Card_Reveal5" || CardSlot(CurrentState) > 0 || pending.Contains("Card_Reveal5")) return true;
            return Request("Card_Reveal5");
        }
        public bool PlayCard(int cardNumber)
        {
            if (cardNumber < 1 || cardNumber > 5 || terminal || hiddenCards[cardNumber - 1]) return false;
            string state = "Card_Play_" + cardNumber.ToString("00");
            if (!CanPlay(state) || pending.Contains(state) || CurrentState == state || pending.Contains("Card_Stow5") || CurrentState == "Card_Stow5") return false;
            if (!IsCardsOpen && !pending.Contains("Card_Reveal5"))
                if (!RevealCards()) return false;
            return Request(state);
        }
        public bool UseSkill() => Play("Skill_BlackOrb");
        public bool StowCards()
        {
            if (terminal || !CanPlay("Card_Stow5")) return false;
            if (CurrentState == "Card_Stow5" || pending.Contains("Card_Stow5")) return true;
            bool queuedFan = pending.Contains("Card_Reveal5");
            foreach (var state in pending) if (CardSlot(state) > 0) queuedFan = true;
            if (!IsCardsOpen && !queuedFan) { ResetCards(); return true; }
            return Request("Card_Stow5");
        }
        public bool HideCard(int cardNumber)
        {
            if (cardNumber < 1 || cardNumber > 5) return false;
            hiddenCards[cardNumber - 1] = true; SetVisibility(CurrentState); return true;
        }
        public void ResetCards() { Array.Clear(hiddenCards, 0, hiddenCards.Length); SetVisibility(CurrentState); }
        bool Request(string state)
        {
            if (terminal || pending.Count >= 16) return false;
            if (!IsBusy && pending.Count == 0) { StartState(state); return true; }
            if (pending.Contains(state)) return false;
            pending.Enqueue(state); return true;
        }
        void StartState(string state)
        {
            requestedState = state;
            SetVisibility(state); animator.Play(Animator.StringToHash("Base Layer." + state), 0, 0f);
        }
        public void OnNo8AnimationEvent(string eventName)
        {
            if (eventName == "CardUse") { int slot = CardSlot(CurrentState); if (slot > 0) HideCard(slot); }
            LastEvent = eventName; EventRaised?.Invoke(eventName); animationEvent.Invoke(eventName);
        }
        void LateUpdate()
        {
            if (!ReadyAnimator()) return;
            if (requestedState != null)
            {
                if (animator.GetCurrentAnimatorStateInfo(0).IsName(requestedState)) requestedState = null;
                else { SetVisibility(requestedState); return; }
            }
            string state = CurrentState;
            if (observedState == "Card_Stow5" && IsIdle(state)) ResetCards();
            observedState = state;
            SetVisibility(state);
            if (!terminal && !IsBusy && !animator.IsInTransition(0) && pending.Count > 0)
            {
                string next = pending.Dequeue();
                if (next == "Card_Stow5" && !IsCardsOpen) ResetCards();
                else if (next == "Card_Reveal5" && state == "Card_SelectIdle5") { /* Fan is already ready. */ }
                else if (CardSlot(next) > 0 && state != "Card_SelectIdle5")
                {
                    // A queued skill may have closed the fan since this card was requested.
                    var tail = pending.ToArray(); pending.Clear(); pending.Enqueue(next);
                    foreach (var item in tail) pending.Enqueue(item);
                    StartState("Card_Reveal5");
                }
                else StartState(next);
            }
        }
        static bool IsIdle(string state) => state == "Idle_Empty" || state == "Idle_HP_Mid" || state == "Idle_HP_Low";
        static bool IsThinkingPose(string state) => state != null && state.StartsWith("Think_", StringComparison.Ordinal)
            && (state.EndsWith("_Enter", StringComparison.Ordinal) || state.EndsWith("_Loop", StringComparison.Ordinal));
        static bool IsFanState(string state) => state == "Card_Reveal5" || state == "Card_SelectIdle5" || state == "Card_Stow5" || CardSlot(state) > 0;
        static string BandIdle(int band) => band == 2 ? "Idle_HP_Low" : band == 1 ? "Idle_HP_Mid" : "Idle_Empty";
        static int CardSlot(string state)
        {
            if (state == null || !state.StartsWith("Card_Play_", StringComparison.Ordinal)) return 0;
            int n; return int.TryParse(state.Substring(10), out n) && n >= 1 && n <= 5 ? n : 0;
        }
        void SetVisibility(string state)
        {
            state = state ?? string.Empty;
            Visible(originalCards, state == "Card_Cascade" || state == "Card_SideShuffle");
            if (state == DrawState && originalCards != null)
                foreach (var renderer in originalCards) if (renderer && renderer.name == DrawnCardName) renderer.enabled = true;   // only the drawn card
            Visible(coffee, state == "Coffee_EmptyCycle"); Visible(orb, state == "Skill_BlackOrb");
            if (combatCards == null) return;
            foreach (var renderer in combatCards)
            {
                if (!renderer) continue;
                int slot; bool known = int.TryParse(renderer.name.Substring(renderer.name.LastIndexOf('_') + 1), out slot) && slot >= 1 && slot <= 5;
                renderer.enabled = IsFanState(state) && known && !hiddenCards[slot - 1];
            }
        }
        static void Visible(Renderer[] list, bool value) { if (list != null) foreach (var renderer in list) if (renderer) renderer.enabled = value; }
        [ContextMenu("Preview/Reveal five cards")] void PreviewReveal() { RevealCards(); }
        [ContextMenu("Preview/Press middle card")] void PreviewCard() { PlayCard(3); }
        [ContextMenu("Preview/Stow cards")] void PreviewStow() { StowCards(); }
        [ContextMenu("Preview/Black orb skill")] void PreviewSkill() { UseSkill(); }
        [ContextMenu("Preview/Return to idle")] void PreviewIdle() { Play(BandIdle(hpBand)); }
    }
}
