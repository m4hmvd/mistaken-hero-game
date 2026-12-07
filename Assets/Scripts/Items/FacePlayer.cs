using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class FacePlayer : MonoBehaviour
    {
        public SpriteRenderer spriteRenderer;
        public bool spriteFacesRight = false;

        private Transform player;

        private void Start()
        {
            if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>();

            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found) player = found.transform;
        }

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
