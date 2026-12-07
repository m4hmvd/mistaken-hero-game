using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class ParkourFallZone : MonoBehaviour
    {
        [SerializeField] private AudioClip fallSound;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerHealth player))
                player.KnockOut(fallSound);
        }
    }
}
