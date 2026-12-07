using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // An invisible zone below the Level 2 rooftops: falling in tells the level manager the player fell.
    public sealed class DeadlyDrop2 : MonoBehaviour
    {
        public Level2Manager manager;

        private bool playerFell;

        // When the player enters (once per fall), tell the level manager.
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
                return;

            if (playerFell)
                return;

            playerFell = true;

            if (manager != null)
                manager.PlayerFell();
        }

        // Leaving the zone resets it for the next fall.
        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
                playerFell = false;
        }
    }
}
