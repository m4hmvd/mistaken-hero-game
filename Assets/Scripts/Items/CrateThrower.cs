using UnityEngine;

namespace EinabMan.Items
{
    [DisallowMultipleComponent]
    public sealed class CrateThrower : MonoBehaviour
    {
        public GameObject cratePrefab;
        public Transform throwOrigin;
        public float range = 8f;
        public float cooldown = 2.2f;
        public float throwSpeed = 5.4f;
        public float upwardSpeed = 4.6f;
        public int maxThrows;
        public bool active;

        private Transform player;
        private Animator animator;
        private EnemyHealth health;
        private SpriteRenderer spriteRenderer;
        private float nextThrowAt;
        private int throws;

        private void Awake()
        {
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found) player = found.transform;
            animator = GetComponent<Animator>();
            health = GetComponent<EnemyHealth>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Activate()
        {
            active = true;
            nextThrowAt = Time.time + 0.25f;
        }

        private void Update()
        {
            if (!active || !player || !cratePrefab) return;
            if (health && health.isDead) return;
            if (maxThrows > 0 && throws >= maxThrows) return;
            if (Time.time < nextThrowAt) return;

            float distance = Mathf.Abs(player.position.x - transform.position.x);
            if (distance > range) return;

            Throw();
        }

        private void Throw()
        {
            nextThrowAt = Time.time + cooldown;
            throws++;

            Vector3 origin = throwOrigin ? throwOrigin.position : transform.position + Vector3.up * 1.2f;
            GameObject crate = Instantiate(cratePrefab, origin, Quaternion.identity);
            CrateProjectile projectile = crate.GetComponent<CrateProjectile>();

            float direction = player.position.x >= transform.position.x ? 1f : -1f;
            if (projectile) projectile.Launch(new Vector2(direction * throwSpeed, upwardSpeed));

            if (animator)
            {
                if (HasParameter(animator, "Punch")) animator.SetTrigger("Punch");
                else if (HasParameter(animator, "Strike")) animator.SetTrigger("Strike");
            }
            if (spriteRenderer) spriteRenderer.flipX = direction < 0f;
        }

        private static bool HasParameter(Animator target, string name)
        {
            foreach (AnimatorControllerParameter parameter in target.parameters)
                if (parameter.name == name) return true;
            return false;
        }
    }
}
