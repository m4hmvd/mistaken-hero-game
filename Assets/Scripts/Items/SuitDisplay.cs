using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class SuitDisplay : MonoBehaviour
    {
        public Animator animator;
        [SerializeField] private string openTrigger = "Open";

        private void Awake()
        {
            if (!animator) animator = GetComponent<Animator>();
        }

        public void Open()
        {
            if (animator) animator.SetTrigger(openTrigger);
        }
    }
}
