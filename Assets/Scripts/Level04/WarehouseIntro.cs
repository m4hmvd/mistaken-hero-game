using System.Collections;
using EinabMan.Player;
using EinabMan.UI;
using EinabMan.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EinabMan.Level04
{
    [DisallowMultipleComponent]
    // Start of Level 4: the entry cutscene (or a dialogue if the video cannot play), then walking into the warehouse.
    public sealed class WarehouseIntro : MonoBehaviour
    {
        // References and camera limits (set in the Inspector).
        [SerializeField] private PlayerHealth player;
        [SerializeField] private PlayerController movement;
        [SerializeField] private PlayerAbilities abilities;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private EinabHud hud;
        [SerializeField] private Transform playerSpawn;
        [SerializeField] private Transform entrance;
        [SerializeField] private Transform warehouseSpawn;
        [SerializeField] private Image fade;
        [SerializeField] private DialogueManager dialogue;
        [SerializeField] private VideoClip entryVideo;
        [SerializeField] private Vector2 introCameraPosition;
        [SerializeField] private Vector2 warehouseCameraMin;
        [SerializeField] private Vector2 warehouseCameraMax;

        [SerializeField] private AudioClip entrySound;
        // The intro steps, and what the intro keeps track of.
        private enum State { Waiting, Dialogue, Entrance, Transition, Complete }
        private State state;
        private Rigidbody2D body;

        // True once the player is inside.
        public bool IsComplete => state == State.Complete;

        // Starts the intro: place the player outside, lock the camera, freeze controls and play the intro.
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
            StartCoroutine(PlayIntro());
        }

        // Every frame at the entrance: show "Enter warehouse" when close and react to E.
        private void Update()
        {
            if (state != State.Entrance || GameMenus.BlocksGameplay) return;

            bool near = Vector2.Distance(player.transform.position, entrance.position) <= 1.5f;
            if (near) hud.ShowInteraction("E - Enter warehouse");
            else hud.HideInteraction();
            if (near && Input.GetKeyDown(KeyCode.E)) StartCoroutine(EnterWarehouse());
        }

        // Plays the video; if it worked, go straight inside. Otherwise play the dialogue and let the player walk in.
        private IEnumerator PlayIntro()
        {
            yield return null;
            yield return CutscenePlayer.Play(this, player, entryVideo, () =>
            {
                ArriveInside();
                state = State.Complete;
            });

            if (IsComplete)
            {
                SetControls(true);
                yield break;
            }

            dialogue.StartDialogue();
            yield return new WaitWhile(() => dialogue.IsPlaying);

            state = State.Entrance;
            SetControls(true);
            hud.SetObjective("Enter the marked warehouse");
        }

        // Fades out, moves the player inside, fades back in.
        private IEnumerator EnterWarehouse()
        {
            state = State.Transition;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(entrySound);
            SetControls(false);
            hud.HideInteraction();
            yield return FadeTo(1f);
            ArriveInside();
            yield return FadeTo(0f);
            SetControls(true);
            state = State.Complete;
        }

        // Puts the player inside the warehouse and sets the checkpoint and camera limits.
        private void ArriveInside()
        {
            PlacePlayer(warehouseSpawn.position);
            player.SetCheckpoint(warehouseSpawn.position);
            cameraFollow.SetBounds(warehouseCameraMin, warehouseCameraMax);
            cameraFollow.SnapToTarget();
        }

        // Fades the black cover in or out.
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

        // Turns the player's controls on or off.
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

        // Moves the player instantly to a position.
        private void PlacePlayer(Vector3 position)
        {
            player.transform.position = position;
            body.position = position;
            body.velocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }
    }
}
