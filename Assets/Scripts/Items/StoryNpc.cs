using System.Collections;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class StoryNpc : MonoBehaviour
    {
        public float interactRange = 2.2f;
        public string prompt = "E  -  TALK";
        public string afterObjective = "Climb to the high rooftop. Basboosa has the key.";
        public string afterObjectiveAfterCat = "The gate key is yours. Enter the rooftop gate.";
        public DialogueLine[] lines;
        public bool oneShot = true;
        public bool useBarks;
        public float barkGap = 2.3f;
        public Color barkColor = new Color(1f, 0.9f, 0.7f);
        public MarketCat cat;

        private Transform player;
        private PlayerHealth playerHealth;
        private DialogueManager dialogue;
        private EinabHud hud;
        private bool near;
        private bool talking;
        private bool talked;

        public bool HasTalked => talked;

        private void Start()
        {
            FindPlayer();
            dialogue = FindObjectOfType<DialogueManager>();
            hud = FindObjectOfType<EinabHud>();
            if (!hud) hud = FindObjectOfType<EinabHud>(true);
        }

        private void Update()
        {
            if (!player) FindPlayer();
            if (!player) return;
            if (!playerHealth) playerHealth = player.GetComponent<PlayerHealth>();

            if (talking)
            {
                if (useBarks) return;

                if (dialogue && !dialogue.IsPlaying)
                {
                    talking = false;
                    talked = true;
                    if (hud)
                    {
                        hud.HideInteraction();
                        hud.SetObjective(cat && cat.HasMeowed && !string.IsNullOrEmpty(afterObjectiveAfterCat)
                            ? afterObjectiveAfterCat
                            : afterObjective);
                    }
                }
                return;
            }

            bool inRange = !playerHealth || !playerHealth.IsKnockedOut;
            if (inRange)
            {
                inRange = Vector2.Distance(transform.position, player.position) <= interactRange &&
                    !(oneShot && talked) && !(dialogue && dialogue.IsPlaying);
            }

            if (inRange != near)
            {
                near = inRange;
                if (hud)
                {
                    if (near) hud.ShowInteraction(prompt);
                    else hud.HideInteraction();
                }
            }

            if (near && Input.GetKeyDown(KeyCode.E))
                Talk();
        }

        public void Talk()
        {
            if (talking || (oneShot && talked)) return;
            if (!dialogue) dialogue = FindObjectOfType<DialogueManager>();
            if (!dialogue || dialogue.IsPlaying) return;

            if (useBarks)
            {
                StartCoroutine(BarkRoutine());
                return;
            }

            if (lines != null && lines.Length > 0)
                dialogue.lines = lines;

            talking = true;
            if (hud) hud.HideInteraction();
            dialogue.StartDialogue();
        }

        private IEnumerator BarkRoutine()
        {
            talking = true;
            if (hud) hud.HideInteraction();

            if (lines != null)
            {
                foreach (DialogueLine line in lines)
                {
                    if (line == null) continue;

                    Transform speaker = line.speakerTransform ? line.speakerTransform : transform;
                    bool talkingParameter = HasTalkingParameter(line.speakerAnimator);
                    if (talkingParameter) line.speakerAnimator.SetBool("isTalking", true);

                    if (dialogue)
                        dialogue.ShowBark(speaker, line.text, barkColor, barkGap);

                    yield return new WaitForSeconds(barkGap);
                    if (talkingParameter) line.speakerAnimator.SetBool("isTalking", false);
                }
            }

            talking = false;
            talked = true;
            if (hud && !string.IsNullOrEmpty(afterObjective)) hud.SetObjective(afterObjective);
        }

        private static bool HasTalkingParameter(Animator target)
        {
            if (!target) return false;
            foreach (AnimatorControllerParameter parameter in target.parameters)
                if (parameter.name == "isTalking") return true;
            return false;
        }

        private void FindPlayer()
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found) player = found.transform;
        }

        private void OnDisable()
        {
            if (hud) hud.HideInteraction();
        }
    }
}
