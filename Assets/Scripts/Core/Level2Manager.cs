using EinabMan.Player;
using UnityEngine;

namespace EinabMan.Core
{
    public class Level2Manager : MonoBehaviour
    {
        public void PlayerFell()
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject == null)
                return;

            PlayerHealth player =
                playerObject.GetComponent<PlayerHealth>();

            if (player == null || player.IsKnockedOut)
                return;

            player.TakeDamage(1);

            if (!player.IsKnockedOut)
                player.RespawnAtCheckpoint();
        }
    }
}