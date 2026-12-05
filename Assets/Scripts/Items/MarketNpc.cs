using System.Collections;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class MarketNpc : MonoBehaviour
    {
        public string[] lines = { "Welcome to the market!" };
        public float triggerRadius = 4f;
        public float cooldown = 12f;
        public bool oneShot;
        public Color barkColor = new Color(1f, 0.92f, 0.78f);

        private Transform player;
        private DialogueManager dialogue;
        private Animator animator;
        private float nextBarkAt;
        private bool hasBarked;
        private Coroutine talkRoutine;

        private void Awake()
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found) player = found.transform;
            dialogue = FindObjectOfType<DialogueManager>();
            animator = GetComponent<Animator>();
        }

        private void Update()
        {
            if (!player || !dialogue || lines.Length == 0) return;
            if (oneShot && hasBarked) return;
            if (Time.time < nextBarkAt) return;
            if (dialogue.IsPlaying) return;
            if (Vector2.Distance(transform.position, player.position) > triggerRadius) return;

            Say(lines[Random.Range(0, lines.Length)]);
        }

        public void Say(string line)
        {
            if (!dialogue || string.IsNullOrWhiteSpace(line)) return;

            hasBarked = true;
            nextBarkAt = Time.time + cooldown;
            dialogue.ShowBark(transform, line, barkColor);

            if (animator && HasTalkingParameter(animator))
            {
                if (talkRoutine != null) StopCoroutine(talkRoutine);
                talkRoutine = StartCoroutine(Talk());
            }
        }

        private IEnumerator Talk()
        {
            animator.SetBool("isTalking", true);
            yield return new WaitForSeconds(1.6f);
            animator.SetBool("isTalking", false);
            talkRoutine = null;
        }

        private static bool HasTalkingParameter(Animator target)
        {
            foreach (AnimatorControllerParameter parameter in target.parameters)
            {
                if (parameter.name == "isTalking") return true;
            }
            return false;
        }
    }
}
