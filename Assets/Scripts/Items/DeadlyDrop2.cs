using EinabMan.Core;
using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class DeadlyDrop2 : MonoBehaviour
    {
        public Level2Manager manager;

        private bool playerFell;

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

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
                playerFell = false;
        }
    }
}
