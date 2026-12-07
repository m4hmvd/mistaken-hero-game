using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // An invisible area below the level: anyone who falls into it loses all hearts and respawns.
    public sealed class FallZone : MonoBehaviour
    {
        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.TryGetComponent<PlayerHealth>(out var player))
                player.Fall();
        }
    }
}
