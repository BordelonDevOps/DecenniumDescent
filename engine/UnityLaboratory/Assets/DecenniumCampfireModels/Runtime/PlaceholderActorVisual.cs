using System;
using UnityEngine;

namespace Decennium.Placeholders
{
    /// <summary>Presentation only. The host supplies already-authorized visual cues.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class PlaceholderActorVisual : MonoBehaviour
    {
        private Animator animator;
        private string locomotion;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
        }

        /// <summary>Plays an existing controller state. Returns false for an unknown cue.</summary>
        public bool PlayVisual(string state, float blendSeconds = 0.08f)
        {
            if (string.IsNullOrEmpty(state)) return false;
            if (animator == null) animator = GetComponent<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            animator.applyRootMotion = false;
            int hash = Animator.StringToHash("Base Layer." + state);
            if (!animator.HasState(0, hash)) return false;
            animator.CrossFadeInFixedTime(hash, Mathf.Max(0f, blendSeconds), 0, 0f);
            locomotion = null;
            return true;
        }

        /// <summary>Call when visual locomotion changes, not to determine legal movement.</summary>
        public bool SetMotion(bool moving, bool running = false, bool crouching = false)
        {
            string next = crouching ? (moving ? "CrouchWalk" : "CrouchIdle")
                : moving ? (running ? "Run" : "Walk") : "Idle";
            if (locomotion == next) return true;
            if (!PlayVisual(next)) return false;
            locomotion = next;
            return true;
        }

        /// <summary>Explicit render-only hand state. Does not equip, sheath, drop or grant a free hand.</summary>
        public int SetHeldWeaponVisible(bool visible) => SetEquipmentGroupVisible("HeldWeapon", visible);
        public int SetShieldVisible(bool visible) => SetEquipmentGroupVisible("Shield", visible);

        /// <summary>Separate default stowed gear (for example mace/daggers). Never toggled with held gear.</summary>
        public int SetStowedWeaponVisible(bool visible) => SetEquipmentGroupVisible("StowedWeapon", visible);

        /// <summary>Optional stowed primary prop. Distinct from the actor's default carried secondary gear.</summary>
        public int SetAlternateStowedWeaponVisible(bool visible)
            => SetEquipmentGroupVisible("AlternateStowedWeapon", visible);

        private int SetEquipmentGroupVisible(string group, bool visible)
        {
            int changed = 0;
            string suffix = "_" + group;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.gameObject.name.EndsWith(suffix, StringComparison.Ordinal)) continue;
                renderer.enabled = visible;
                changed++;
            }
            return changed;
        }

        /// <summary>View-level playback rate, independent of the engine clock.</summary>
        public void SetPlaybackRate(float speed)
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (animator != null) animator.speed = Mathf.Max(0f, speed);
        }
    }
}
