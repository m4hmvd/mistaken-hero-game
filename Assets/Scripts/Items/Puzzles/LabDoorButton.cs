using System.Collections;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // The button that opens the lab door: idle blinking frames, then a press animation.
    public sealed class LabDoorButton : MonoBehaviour
    {
        // Frames, animator and speeds (set in the Inspector).
        public Sprite[] frames;
        public SpriteRenderer spriteRenderer;
        public Animator animator;
        [SerializeField] private string pressTrigger = "Press";
        [Min(0.1f)] public float idleFps = 4f;
        [Min(0.1f)] public float pressFps = 14f;

        // What the button keeps track of.
        private int frame;
        private float timer;
        private bool pressed;

        // Before start: find its parts and show the first frame.
        private void Awake()
        {
            if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
            if (!animator) animator = GetComponent<Animator>();
            frame = 0;
            Show();
        }

        // Every frame (only without an animator): loop the first 3 idle frames.
        private void Update()
        {
            if (animator || pressed || frames == null || frames.Length < 4) return;
            timer += Time.deltaTime;
            if (timer < 1f / idleFps) return;
            timer = 0f;
            frame = (frame + 1) % 3;
            Show();
        }

        // Presses the button once (uses the animator if there is one, otherwise plays the frames).
        public void Press()
        {
            if (pressed) return;
            pressed = true;
            StopAllCoroutines();
            if (animator)
            {
                animator.SetTrigger(pressTrigger);
                return;
            }
            StartCoroutine(PressRoutine());
        }

        // Plays the press frames one after another and stays on the last one.
        private IEnumerator PressRoutine()
        {
            int start = frames != null && frames.Length >= 6 ? 3 : 0;
            for (int i = start; i < frames.Length; i++)
            {
                frame = i;
                Show();
                yield return new WaitForSeconds(1f / pressFps);
            }
            frame = frames.Length - 1;
            Show();
        }

        // Shows the current frame.
        private void Show()
        {
            if (spriteRenderer && frames != null && frames.Length > 0)
                spriteRenderer.sprite = frames[Mathf.Clamp(frame, 0, frames.Length - 1)];
        }
    }
}
