using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // An invisible zone under a jump: touching it knocks the player out (they respawn at the checkpoint).
    public sealed class ParkourFallZone : MonoBehaviour
    {
        [SerializeField] private AudioClip fallSound;

        // When the player enters the zone, knock them out with the fall sound.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerHealth player))
                player.KnockOut(fallSound);
        }
    }
}
