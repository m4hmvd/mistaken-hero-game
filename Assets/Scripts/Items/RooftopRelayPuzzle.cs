using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class RooftopRelayPuzzle : MonoBehaviour
    {
        private enum Direction { Right, Up, Left }

        [Serializable]
        private sealed class Relay
        {
            public Transform station;
            public Transform pointer;
            public Direction startDirection;
            public Direction targetDirection;
            [NonSerialized] public Direction currentDirection;
        }

        [SerializeField] private Relay[] relays = Array.Empty<Relay>();
        [SerializeField] private Text clueText;
        [SerializeField] private SpriteRenderer interactPrompt;
        [SerializeField] private Gate gate;
        [SerializeField] private Transform player;
        [SerializeField, Min(0.1f)] private float interactRange = 1.15f;
        [SerializeField] private UnityEvent onSolved;

        private bool solved;

        private void Start()
        {
            if (!player)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject) player = playerObject.transform;
            }
            for (int i = 0; i < relays.Length; i++)
            {
                Relay relay = relays[i];
                relay.currentDirection = relay.startDirection;
                ShowDirection(relay);
            }

            if (clueText)
            {
                clueText.text = "SERVICE ROUTE";
                for (int i = 0; i < relays.Length; i++)
                    clueText.text += $"\n{i + 1}   {relays[i].targetDirection.ToString().ToUpperInvariant()}";
            }
        }

        private void Update()
        {
            if (solved) return;

            Relay nearest = player ? FindNearestRelay() : null;
            if (interactPrompt) interactPrompt.enabled = nearest != null;
            if (nearest == null) return;

            if (interactPrompt)
                interactPrompt.transform.position = nearest.station.position + new Vector3(0.65f, 0.65f, 0f);
            if (!Input.GetKeyDown(KeyCode.E)) return;

            nearest.currentDirection = (Direction)(((int)nearest.currentDirection + 1) % 3);
            ShowDirection(nearest);

            foreach (Relay relay in relays)
                if (relay.currentDirection != relay.targetDirection) return;

            solved = true;
            if (interactPrompt) interactPrompt.enabled = false;
            if (gate) gate.Open();
            if (clueText) clueText.text = "SERVICE ROUTE\nGATE OPEN";
            onSolved?.Invoke();
        }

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

        private static void ShowDirection(Relay relay)
        {
            if (relay.pointer)
                relay.pointer.localRotation = Quaternion.Euler(0f, 0f, (int)relay.currentDirection * 90f);
        }
    }
}
