using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace No8.CombatV004
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class No8CombatAnimationPlayer : MonoBehaviour
    {
        [Serializable] public class EventSignal : UnityEvent<string> { }
        public EventSignal animationEvent = new EventSignal();
        [SerializeField] Renderer[] originalCards, coffee, combatCards, orb;
        Animator animator;
        public string LastEvent { get; private set; }
        public event Action<string> EventRaised;
        void Awake() { animator = GetComponent<Animator>(); }
        void OnEnable() { Play("Idle_Empty"); }
        public bool Play(string state)
        {
            if (!animator) animator = GetComponent<Animator>();
            int hash = Animator.StringToHash("Base Layer." + state);
            if (!isActiveAndEnabled || !animator.runtimeAnimatorController || !animator.HasState(0, hash)) return false;
            SetVisibility(state); animator.Play(hash, 0, 0f); return true;
        }
        public bool RevealCards() => Play("Card_Reveal5");
        public bool PlayCard(int cardNumber)
        {
            if (cardNumber < 1 || cardNumber > 5) return false;
            return Play("Card_Play_" + cardNumber.ToString("00"));
        }
        public bool UseSkill() => Play("Skill_BlackOrb");
        public void OnNo8AnimationEvent(string eventName)
        {
            LastEvent = eventName; EventRaised?.Invoke(eventName); animationEvent.Invoke(eventName);
        }
        void LateUpdate()
        {
            if (!animator || !animator.runtimeAnimatorController) return;
            var info = animator.GetCurrentAnimatorStateInfo(0);
            SetVisibility(info.IsName("Card_Cascade") ? "Card_Cascade" : info.IsName("Card_SideShuffle") ? "Card_SideShuffle" :
                info.IsName("Coffee_EmptyCycle") ? "Coffee_EmptyCycle" : info.IsName("Skill_BlackOrb") ? "Skill_BlackOrb" :
                info.IsName("Card_Reveal5") || info.IsName("Card_SelectIdle5") || Enumerable.Range(1, 5).Any(i => info.IsName("Card_Play_" + i.ToString("00"))) ? "CombatCards" : "Idle");
        }
        void SetVisibility(string state)
        {
            Visible(originalCards, state == "Card_Cascade" || state == "Card_SideShuffle");
            Visible(coffee, state == "Coffee_EmptyCycle"); Visible(orb, state == "Skill_BlackOrb");
            Visible(combatCards, state == "CombatCards" || state == "Card_Reveal5" || state == "Card_SelectIdle5" || state.StartsWith("Card_Play_"));
        }
        static void Visible(Renderer[] list, bool value) { if (list != null) foreach (var r in list) if (r) r.enabled = value; }
        [ContextMenu("Preview/Reveal five cards")] void PreviewReveal() { RevealCards(); }
        [ContextMenu("Preview/Press middle card")] void PreviewCard() { PlayCard(3); }
        [ContextMenu("Preview/Black orb skill")] void PreviewSkill() { UseSkill(); }
        [ContextMenu("Preview/Return to idle")] void PreviewIdle() { Play("Idle_Empty"); }
    }
}
