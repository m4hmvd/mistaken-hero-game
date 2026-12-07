using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // An invisible area that saves the player's respawn point when they walk through it.
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private Vector2 spawnOffset;

        // Player walked in: save this spot (plus the offset) as their checkpoint.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerHealth>(out var player))
                player.SetCheckpoint(transform.TransformPoint(spawnOffset));
        }
    }
}
