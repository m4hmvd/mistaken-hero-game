using System.Collections;
using EinabMan.Player;
using EinabMan.UI;
using EinabMan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    public sealed class WarehouseIntro : MonoBehaviour
    {
        [SerializeField] private PlayerHealth player;
        [SerializeField] private PlayerController movement;
        [SerializeField] private PlayerAbilities abilities;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private EinabHud hud;
        [SerializeField] private Transform playerSpawn;
        [SerializeField] private Transform entrance;
        [SerializeField] private Transform warehouseSpawn;
        [SerializeField] private Image fade;
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private Text dialogueText;
        [SerializeField] private Vector2 introCameraPosition;
        [SerializeField] private Vector2 warehouseCameraMin;
        [SerializeField] private Vector2 warehouseCameraMax;

        [SerializeField] private AudioClip dialogueSound;
        [SerializeField] private AudioClip entrySound;
        private enum State { Waiting, Dialogue, Entrance, Transition, Complete }
        private State state;
        private int line;
        private float nextLineAt;
        private Rigidbody2D body;
        private readonly string[] dialogue =
        {
            "Salma: This is Al-Aqrab's warehouse.",
            "Salma: The delivery records could lead us to the stolen research.",
            "EinabMan: I'll get inside and find them."
        };

        public bool IsComplete => state == State.Complete;

        public void Begin()
        {
            body = player.GetComponent<Rigidbody2D>();
            PlacePlayer(playerSpawn.position);
            cameraFollow.SetBounds(introCameraPosition, introCameraPosition);
            cameraFollow.SnapToTarget();
            SetControls(false);
            var animator = player.GetComponent<Animator>();
            animator.SetBool("GroundAnimation", true);
            animator.SetFloat("SpeedAnimation", 0f);
            animator.Play("Base Layer.Idle", 0, 0f);
            state = State.Dialogue;
            line = 0;
            ShowLine();
        }

        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            HandleInteraction(Input.GetKeyDown(KeyCode.E));
        }

        private void HandleInteraction(bool interact)
        {
            if (state == State.Dialogue && (interact || Time.time >= nextLineAt))
            {
                line++;
                if (line < dialogue.Length) ShowLine();
                else
                {
                    state = State.Entrance;
                    SetControls(true);
                    dialoguePanel.SetActive(false);
                    hud.HideInteraction();
                    hud.SetObjective("Enter the marked warehouse");
                }
            }
            else if (state == State.Entrance)
            {
                bool near = Vector2.Distance(player.transform.position, entrance.position) <= 1.5f;
                if (near) hud.ShowInteraction("E - Enter warehouse");
                else hud.HideInteraction();
                if (near && interact) StartCoroutine(EnterWarehouse());
            }
        }

        private void ShowLine()
        {
            dialoguePanel.SetActive(true);
            dialogueText.text = dialogue[line];
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(dialogueSound);
            nextLineAt = Time.time + 3.3f;
        }

        private IEnumerator EnterWarehouse()
        {
            state = State.Transition;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(entrySound);
            SetControls(false);
            hud.HideInteraction();
            yield return FadeTo(1f);
            PlacePlayer(warehouseSpawn.position);
            player.SetCheckpoint(warehouseSpawn.position);
            cameraFollow.SetBounds(warehouseCameraMin, warehouseCameraMax);
            cameraFollow.SnapToTarget();
            yield return FadeTo(0f);
            SetControls(true);
            state = State.Complete;
        }

        private IEnumerator FadeTo(float target)
        {
            if (!fade) yield break;
            Color color = fade.color;
            float start = color.a;
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                color.a = Mathf.Lerp(start, target, t / 0.35f);
                fade.color = color;
                yield return null;
            }
            color.a = target;
            fade.color = color;
        }

        private void SetControls(bool enabled)
        {
            if (!enabled)
            {
                abilities.CancelPendingActions();
                body.velocity = Vector2.zero;
            }
            movement.enabled = enabled;
            abilities.enabled = enabled;
        }

        private void PlacePlayer(Vector3 position)
        {
            player.transform.position = position;
            body.position = position;
            body.velocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
    }
}
