using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private Vector2 spawnOffset;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerHealth>(out var player))
                player.SetCheckpoint(transform.TransformPoint(spawnOffset));
        }
    }
}
