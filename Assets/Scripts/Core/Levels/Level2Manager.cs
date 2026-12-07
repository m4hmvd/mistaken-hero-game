using System.Collections;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.Core
{
    // Runs Level 2 (the rooftop trail): crossing, fighting guards, opening the parcel and solving the switch route.
    public class Level2Manager : MonoBehaviour
    {
        // The steps of the level, in order.
        private enum Stage { Briefing, Crossing, Fight, Parcel, Route, Exit, Complete }

        // Things in the scene this manager needs (set in the Inspector).
        [SerializeField] private PlayerHealth player;
        [SerializeField] private EinabHud hud;
        [SerializeField] private DialogueManager dialogue;
        [SerializeField] private Transform checkpoint;
        [SerializeField] private EnemyHealth[] henchmen;
        [SerializeField] private SpriteRenderer parcel;
        [SerializeField] private Sprite routeMap;
        [SerializeField] private Transform photographer;
        [SerializeField] private GameObject flash;
        [SerializeField] private AudioClip shutterSound;
        [SerializeField] private SpriteRenderer[] routeSwitches;
        [SerializeField] private Sprite activeSwitch;
        [SerializeField] private Gate exitGate;
        [SerializeField] private Transform exitThreshold;
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip rooftopMusic;
        [SerializeField] private AudioClip routeSwitchSound;

        // Names shown for the three switches, in the correct order.
        private static readonly string[] SwitchNames = { "Tank", "Dish", "Stairs" };
        private static readonly Color DialogueColor = new Color(1f, .88f, .67f);
        private Stage stage;
        private int routeStep;
        private string currentPrompt;

        // At start: play rooftop music, set the HUD title and wait for the intro dialogue to end.
        private void Start()
        {
            if (AudioManager.Instance) AudioManager.Instance.PlayMusic(rooftopMusic);
            hud.SetLevel(EinabHud.Stage.RooftopTrail);
            hud.SetObjective("Find the missing parcel", 25);
            dialogue.onDialogueEnd.AddListener(BeginCrossing);
        }

        // Clean up the dialogue listener when the level closes.
        private void OnDestroy()
        {
            if (dialogue) dialogue.onDialogueEnd.RemoveListener(BeginCrossing);
        }

        // Called when the intro dialogue finishes: the player can start moving.
        private void BeginCrossing()
        {
            stage = Stage.Crossing;
            hud.SetObjective("Jump, then Shift to dash", 25);
        }

        // Every frame: move the level forward when the player reaches the next goal.
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (dialogue.IsPlaying) return;
            if (player.IsKnockedOut)
            {
                SetPrompt(null);
                return;
            }

            // Reached the checkpoint: time to fight the guards.
            Vector2 position = player.transform.position;
            if (stage == Stage.Crossing && position.x >= checkpoint.position.x)
            {
                stage = Stage.Fight;
                hud.SetObjective("Clear both rooftop guards", 24);
            }

            // All guards beaten: go inspect the parcel.
            if (stage == Stage.Fight && HenchmenDefeated())
            {
                stage = Stage.Parcel;
                hud.SetObjective("Inspect the marked parcel", 25);
            }

            // Show "Press E" prompts and react when the player presses E.
            Transform target = NearbyTarget(out string prompt);
            SetPrompt(prompt);
            if (target && Input.GetKeyDown(KeyCode.E) && !Input.GetKey(KeyCode.I))
                Interact(target);

            // Walked through the open gate: load Level 3.
            if (stage == Stage.Exit && exitGate.IsOpen && position.x >= exitThreshold.position.x &&
                Mathf.Abs(position.y - exitThreshold.position.y) < .85f)
            {
                stage = Stage.Complete;
                SceneManager.LoadScene("Level03");
            }
        }

        // True when every guard is knocked out.
        private bool HenchmenDefeated()
        {
            foreach (EnemyHealth enemy in henchmen)
                if (enemy && !enemy.isDead) return false;
            return true;
        }

        // Finds the parcel or switch the player is standing next to, and the text to show for it.
        private Transform NearbyTarget(out string prompt)
        {
            prompt = null;
            if (stage == Stage.Parcel && Nearby(parcel.transform))
            {
                prompt = "Open marked parcel";
                return parcel.transform;
            }

            if (stage == Stage.Route)
            {
                for (int i = 0; i < routeSwitches.Length; i++)
                {
                    if (i < routeStep || !Nearby(routeSwitches[i].transform)) continue;
                    prompt = "Use " + SwitchNames[i] + " switch";
                    return routeSwitches[i].transform;
                }
            }
            return null;
        }

        // True when the player is close enough to touch something.
        private bool Nearby(Transform target)
        {
            Vector2 offset = player.transform.position - target.position;
            return Mathf.Abs(offset.x) <= 1.35f && Mathf.Abs(offset.y) <= 1.4f;
        }

        // Handles pressing E on the parcel or on a switch (switches must be used in the map's order).
        private void Interact(Transform target)
        {
            if (stage == Stage.Parcel && target == parcel.transform)
            {
                OpenParcel();
                return;
            }

            // A wrong switch only shows a hint; the right one lights up and moves to the next step.
            if (stage != Stage.Route) return;
            if (target != routeSwitches[routeStep].transform)
            {
                hud.SetObjective("Check the map [I]", 25);
                dialogue.ShowBark(target, "Wrong switch. Follow the map.", DialogueColor, 1.8f);
                return;
            }

            routeSwitches[routeStep].sprite = activeSwitch;
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(routeSwitchSound);
            routeStep++;
            if (routeStep < routeSwitches.Length)
            {
                hud.SetObjective($"Follow the map [I]  {routeStep}/3", 24);
                return;
            }

            stage = Stage.Exit;
            hud.SetObjective("Enter the market gate", 25);
            exitGate.Open();
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(openSound);
        }

        // Opening the parcel: gives the map, plays the camera flash and starts the switch puzzle.
        private void OpenParcel()
        {
            PlayerInventory.CollectStoryItem("Marked Parcel", parcel.sprite,
                description: "The recovered parcel bears Al-Aqrab's scorpion stamp.");
            PlayerInventory.CollectStoryItem("Scorpion Route Map", routeMap, routeMap,
                "The delivery slip shows which switches open the stair gate. Read the symbols from left to right.");
            parcel.gameObject.SetActive(false);
            flash.SetActive(true);
            StartCoroutine(HideFlash());
            if (AudioManager.Instance) AudioManager.Instance.PlaySFX(shutterSound);
            dialogue.ShowBark(photographer, "Caught him with the parcel!", DialogueColor, 2.6f);
            stage = Stage.Route;
            hud.SetObjective("Follow the map [I]  0/3", 24);
        }

        // Turns the camera flash off after a blink.
        private IEnumerator HideFlash()
        {
            yield return new WaitForSeconds(.12f);
            flash.SetActive(false);
        }

        // Shows or hides the "Press E" prompt (only when the text actually changes).
        private void SetPrompt(string message)
        {
            if (message == currentPrompt) return;
            currentPrompt = message;
            if (message == null) hud.HideInteraction();
            else hud.ShowInteraction(message);
        }

        // Called by fall zones: the player fell off the roof.
        public void PlayerFell()
        {
            if (player) player.Fall();
        }
    }
}
