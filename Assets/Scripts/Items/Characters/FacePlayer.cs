using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    // Makes a character's picture always turn toward the player.
    public sealed class FacePlayer : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public bool spriteFacesRight = false;

        private Transform player;

        // At start: find the picture and the player.
        private void Start()
        {
            if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();

            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found) player = found.transform;
        }

        // Every frame: flip the picture so it faces the player.
        private void Update()
        {
            if (!player)
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found) player = found.transform;
            }
            if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();
            if (!player || !spriteRenderer) return;

            bool playerIsRight = player.position.x > transform.position.x;
            spriteRenderer.flipX = spriteFacesRight ? !playerIsRight : playerIsRight;
        }
    }
}
