using UnityEngine;

namespace No8.Character
{
    /// <summary>Attach to the same root as the supplied Animator. Owns layer 0 and prop visibility.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class No8AnimationPlayer : MonoBehaviour
    {
        public enum ActionKind { Idle, Cascade, SideShuffle, Coffee, Damage }
        [SerializeField] private Renderer[] cardRenderers;
        [SerializeField] private Renderer[] coffeeRenderers;
        private Animator animator;
        private int requestedState;
        private bool enteredRequestedState;
        public ActionKind CurrentAction { get; private set; }
        public bool IsBusy => CurrentAction != ActionKind.Idle;
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle_Empty");

        private void Awake() { animator = GetComponent<Animator>(); }
        private void OnEnable() { ReturnToIdle(); }
        private void OnDisable() { SetProps(ActionKind.Idle); CurrentAction = ActionKind.Idle; }

        public bool TryPlayCascade() => TryAction(ActionKind.Cascade, "Card_Cascade");
        public bool TryPlaySideShuffle() => TryAction(ActionKind.SideShuffle, "Card_SideShuffle");
        public bool TryPlayCoffee() => TryAction(ActionKind.Coffee, "Coffee_EmptyCycle");
        // Damage takes priority, including a new hit during an existing damage animation.
        public bool PlayDamage() => Play(ActionKind.Damage, "Damage_Empty", .08f);
        public bool ReturnToIdle() => Play(ActionKind.Idle, "Idle_Empty", 0f);

        private bool TryAction(ActionKind kind, string state)
        {
            if (IsBusy) return false;
            return Play(kind, state, .12f);
        }
        private bool Play(ActionKind kind, string state, float blendSeconds)
        {
            if (!animator) animator = GetComponent<Animator>();
            if (!isActiveAndEnabled || !animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController) return false;
            int hash = Animator.StringToHash("Base Layer." + state);
            if (!animator.HasState(0, hash)) return false;
            // Hide held items synchronously: the source pose may remain during a crossfade.
            SetProps(kind);
            bool restart = kind == CurrentAction;
            CurrentAction = kind;
            requestedState = hash;
            enteredRequestedState = kind == ActionKind.Idle;
            if (blendSeconds <= 0f || restart) animator.Play(hash, 0, 0f);
            else animator.CrossFadeInFixedTime(hash, blendSeconds, 0, 0f);
            return true;
        }
        private void LateUpdate()
        {
            if (!animator || !animator.runtimeAnimatorController) return;
            int current = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            if (current == requestedState) enteredRequestedState = true;
            if (enteredRequestedState && !animator.IsInTransition(0) && current == Idle)
                CurrentAction = ActionKind.Idle;
            SetProps(CurrentAction);
        }
        private void SetProps(ActionKind kind)
        {
            SetVisible(cardRenderers, kind == ActionKind.Cascade || kind == ActionKind.SideShuffle);
            SetVisible(coffeeRenderers, kind == ActionKind.Coffee);
        }
        private static void SetVisible(Renderer[] renderers, bool visible)
        {
            if (renderers == null) return;
            foreach (var renderer in renderers) if (renderer) renderer.enabled = visible;
        }
    }
}
