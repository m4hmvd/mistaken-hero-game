using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // The glass case holding the hero suit; it can play its "open" animation.
    public sealed class SuitDisplay : MonoBehaviour
    {
        public Animator animator;
        [SerializeField] private string openTrigger = "Open";

        // Before start: find the animator if it was not set.
        private void Awake()
        {
            if (!animator) animator = GetComponent<Animator>();
        }

        // Plays the opening animation.
        public void Open()
        {
            if (animator) animator.SetTrigger(openTrigger);
        }
    }
}
