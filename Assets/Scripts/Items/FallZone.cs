using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class FallZone : MonoBehaviour
    {
        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerHealth>(out var player))
                player.TakeDamage(player.CurrentHealth);
        }
    }
}
