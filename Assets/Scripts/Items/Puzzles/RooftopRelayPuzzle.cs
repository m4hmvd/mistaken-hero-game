using EinabMan.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using EinabMan.Core;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // Level 7 relay puzzle: press E at each relay to turn its pointer (Right, Up, Left). When every relay matches the clue board, power flows along the cable to the tower shutter.
    public sealed class RooftopRelayPuzzle : MonoBehaviour
    {
        // The three directions a relay pointer can face.
        private enum Direction { Right, Up, Left }

        // One relay station: its pointer, its starting and correct direction, and its cable pieces.
        [Serializable]
        private sealed class Relay
        {
            public Transform station;
            public Transform pointer;
            public Direction startDirection;
            public Direction targetDirection;
            [NonSerialized] public Direction currentDirection;
            [NonSerialized] public LineRenderer cable;
            [NonSerialized] public LineRenderer indicator;
            public TMP_Text label;
        }

        // Settings and references you can change in the Inspector.
        [SerializeField] private Relay[] relays = Array.Empty<Relay>();
        [SerializeField] private TMP_Text clueText;
        [SerializeField] private Level7Manager level;
        [SerializeField] private SpriteRenderer interactPrompt;
        [SerializeField] private Transform player;
        [SerializeField, Min(0.1f)] private float interactRange = 1.15f;
        [SerializeField] private UnityEvent onSolved;
        [SerializeField] private Transform powerTarget;
        [SerializeField] private AudioSource effects;
        [SerializeField] private AudioClip relayChime;

        // Colours, cable shapes and what the puzzle keeps track of.
        private static readonly Color Copper = new Color(0.88f, 0.58f, 0.30f);
        private static readonly Color CableBorder = new Color(0.17f, 0.10f, 0.09f);
        private static readonly Color Powered = new Color(0.44f, 1f, 0.69f);
        private Vector3[] cableRoute;
        private LineRenderer shutterLight;
        private Material cableMaterial;
        private float cableHeight;

        private bool solved;

        // How many relays are correct, and how many there are (shown on the HUD).
        public int AlignedCount { get; private set; }
        public int RelayCount => relays.Length;

        // At start: find the player, draw the cables, set each relay to its start direction, and write the clue board text.
        private void Start()
        {
            if (!player)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject) player = playerObject.transform;
            }
            if (powerTarget && relays.Length > 0 && relays[0].station)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader) cableMaterial = new Material(shader) { mainTexture = Texture2D.whiteTexture };
                BuildShutterCable();
            }
            for (int i = 0; i < relays.Length; i++)
            {
                Relay relay = relays[i];
                relay.currentDirection = relay.startDirection;
                if (cableRoute != null && relay.station) BuildFeedback(relay);
                if (relay.label) relay.label.text = RelayLetter(i);
                ShowDirection(relay);
            }

            if (clueText)
            {
                string[] directions = new string[relays.Length];
                for (int i = 0; i < relays.Length; i++)
                    directions[i] = $"{RelayLetter(i)} {relays[i].targetDirection.ToString().ToUpperInvariant()}";

                clueText.text = "<b><color=#EAB16C><size=19>TOWER MAINTENANCE</size></color></b>\n" +
                    "<color=#FFEBC5>" + string.Join("    ", directions) + "</color>";
            }
            RefreshProgress();
        }

        // Clean up the made-up cable material when removed.
        private void OnDestroy()
        {
            if (cableMaterial) Destroy(cableMaterial);
        }

        // Every frame: show the E prompt next to the nearest relay and turn it when E is pressed.
        private void Update()
        {
            if (GameMenus.BlocksGameplay) return;
            if (solved) return;

            Relay nearest = player ? FindNearestRelay() : null;
            if (interactPrompt) interactPrompt.enabled = nearest != null;
            if (nearest == null) return;

            if (interactPrompt)
                interactPrompt.transform.position = nearest.station.position + new Vector3(0.65f, 0.65f, 0f);
            if (!Input.GetKeyDown(KeyCode.E)) return;

            TurnRelay(nearest);
        }

        // Turns a relay number into a letter (0 = A, 1 = B, ...).
        private static string RelayLetter(int index) => ((char)('A' + index)).ToString();

        // Turns a relay one step; chimes when it is correct. When all are correct, send power.
        private void TurnRelay(Relay nearest)
        {
            nearest.currentDirection = (Direction)(((int)nearest.currentDirection + 1) % 3);
            ShowDirection(nearest);
            if (nearest.currentDirection == nearest.targetDirection && effects && relayChime)
                effects.PlayOneShot(relayChime, 0.7f);

            RefreshProgress();
            if (AlignedCount != relays.Length) return;

            solved = true;
            if (interactPrompt) interactPrompt.enabled = false;
            StartCoroutine(SendPower());
        }

        // Counts the correct relays and tells the level.
        private void RefreshProgress()
        {
            AlignedCount = 0;
            foreach (Relay relay in relays)
                if (relay.currentDirection == relay.targetDirection) AlignedCount++;

            if (level) level.OnRelayProgress();
        }

        // Animates power travelling along the cable, updates the clue board and fires the "solved" event.
        private IEnumerator SendPower()
        {
            if (cableRoute != null)
            {
                LineRenderer poweredCable = CreateLine("Shutter power", 0.10f, -4);
                poweredCable.startColor = Powered;
                poweredCable.endColor = new Color(0.94f, 1f, 0.81f);
                poweredCable.startWidth = poweredCable.endWidth = 0.155f;
                float length = 0f;
                for (int i = 1; i < cableRoute.Length; i++)
                    length += Vector3.Distance(cableRoute[i - 1], cableRoute[i]);

                const float powerTime = 1.15f;
                for (float time = 0f; time < powerTime; time += Time.deltaTime)
                {
                    ShowPowerFlow(poweredCable, length * time / powerTime);
                    yield return null;
                }

                poweredCable.positionCount = cableRoute.Length;
                poweredCable.SetPositions(cableRoute);
                poweredCable.startColor = poweredCable.endColor = Powered;
                poweredCable.startWidth = poweredCable.endWidth = 0.1f;
                shutterLight.startColor = shutterLight.endColor = Powered;
            }

            if (clueText) clueText.text = "<color=#FFEBC5>TOWER MAINTENANCE</color>\n<color=#83FFB0>SHUTTER POWERED</color>";
            onSolved?.Invoke();
        }

        // Draws the cable from the first relay to the shutter.
        private void BuildShutterCable()
        {
            Vector3 shutter = powerTarget.position;
            cableHeight = shutter.y + 0.56f;
            float frameEdge = shutter.x - 1.32f;
            float lightHeight = shutter.y + 2.54f;
            cableRoute = new[]
            {
                new Vector3(relays[0].station.position.x + 0.60f, cableHeight),
                new Vector3(frameEdge, cableHeight),
                new Vector3(frameEdge, lightHeight),
                new Vector3(shutter.x - 0.13f, lightHeight),
            };

            DrawCable("Shutter cable", cableRoute);
            shutterLight = CreateLine("Shutter indicator", 0.05f, -3);
            shutterLight.positionCount = 12;
            shutterLight.loop = true;
            shutterLight.startColor = shutterLight.endColor = Copper;
            for (int i = 0; i < shutterLight.positionCount; i++)
            {
                float angle = 2f * Mathf.PI * i / shutterLight.positionCount;
                shutterLight.SetPosition(i, new Vector3(shutter.x + Mathf.Cos(angle) * 0.13f,
                    lightHeight + Mathf.Sin(angle) * 0.13f));
            }
        }

        // Shows how far the power has travelled along the cable.
        private void ShowPowerFlow(LineRenderer line, float distance)
        {
            line.positionCount = cableRoute.Length;
            line.SetPosition(0, cableRoute[0]);
            for (int i = 1; i < cableRoute.Length; i++)
            {
                Vector3 from = cableRoute[i - 1];
                Vector3 to = cableRoute[i];
                float segment = Vector3.Distance(from, to);
                if (distance < segment)
                {
                    line.SetPosition(i, Vector3.MoveTowards(from, to, distance));
                    line.positionCount = i + 1;
                    return;
                }

                line.SetPosition(i, to);
                distance -= segment;
            }
        }

        // Draws a relay's own cable piece and direction indicator.
        private void BuildFeedback(Relay relay)
        {
            Vector3 socket = relay.station.position + new Vector3(0.30f, 0.29f);
            Vector3 mount = socket + Vector3.right * 0.30f;
            relay.cable = DrawCable("Relay cable", new[] { socket, mount, new Vector3(mount.x, cableHeight) });
            relay.indicator = CreateLine("Relay indicator", 0.075f, -3);
        }

        // Draws one cable (a dark border with a copper line on top).
        private LineRenderer DrawCable(string label, Vector3[] points)
        {
            LineRenderer border = CreateLine(label + " casing", 0.18f, -6);
            border.startColor = border.endColor = CableBorder;
            border.positionCount = points.Length;
            border.SetPositions(points);

            LineRenderer core = CreateLine(label, 0.10f, -5);
            core.startColor = core.endColor = Copper;
            core.positionCount = points.Length;
            core.SetPositions(points);
            return core;
        }

        // Creates one line for drawing cables.
        private LineRenderer CreateLine(string label, float width, int order)
        {
            var line = new GameObject(label).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            if (cableMaterial) line.sharedMaterial = cableMaterial;
            line.useWorldSpace = true;
            line.startWidth = line.endWidth = width;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.sortingLayerName = "Player";
            line.sortingOrder = order;
            return line;
        }

        // Finds the closest relay within reach of the player.
        private Relay FindNearestRelay()
        {
            Relay nearest = null;
            float bestDistance = interactRange * interactRange;
            Vector2 playerPosition = player.position;
            foreach (Relay relay in relays)
            {
                if (!relay.station) continue;
                float distance = (playerPosition - (Vector2)relay.station.position).sqrMagnitude;
                if (distance > bestDistance) continue;
                bestDistance = distance;
                nearest = relay;
            }

            return nearest;
        }

        // Points a relay's arrow in its current direction.
        private static void ShowDirection(Relay relay)
        {
            if (relay.pointer)
                relay.pointer.localRotation = Quaternion.Euler(0f, 0f, (int)relay.currentDirection * 90f);

            bool correct = relay.currentDirection == relay.targetDirection;
            if (relay.label) relay.label.color = correct ? Powered : new Color(1f, 0.9f, 0.7f);
            if (!relay.indicator) return;
            relay.cable.startColor = relay.cable.endColor = correct ? Powered : Copper;
            relay.indicator.startColor = relay.indicator.endColor = correct ? Powered : new Color(1f, 0.72f, 0.29f);
            Vector3 marker = relay.station.position + new Vector3(0.44f, 1.86f);
            relay.indicator.positionCount = correct ? 3 : 2;
            relay.indicator.SetPosition(0, marker + new Vector3(-0.12f, 0.02f));
            relay.indicator.SetPosition(1, marker + (correct ? new Vector3(-0.035f, -0.06f) : new Vector3(0.12f, 0.02f)));
            if (correct) relay.indicator.SetPosition(2, marker + new Vector3(0.13f, 0.12f));
        }
    }
}
