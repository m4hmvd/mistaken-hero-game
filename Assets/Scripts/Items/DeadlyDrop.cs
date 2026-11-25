using EinabMan.Core;
using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class DeadlyDrop : MonoBehaviour
    {
        public Level1Manager manager;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            if (!other.TryGetComponent<PlayerHealth>(out var player)) return;

            if (manager) manager.PlayerFell();
            else player.RespawnAtCheckpoint();
        }
    }
}
