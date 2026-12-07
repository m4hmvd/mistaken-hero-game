using UnityEngine;
using EinabMan.Player;

public class Rock : MonoBehaviour
{
    public float damage = 1f;

    private Rigidbody2D rb;
    private bool hasHit;
    private LayerMask blockingLayers;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void LaunchTowards(Vector2 target, float speed, LayerMask terrainLayers = default)
    {
        blockingLayers = terrainLayers;
        Vector2 offset = target - rb.position;
        float flightTime = Mathf.Max(0.32f, Mathf.Abs(offset.x) / Mathf.Max(0.1f, speed));
        Vector2 velocity = offset / flightTime;
        velocity.y -= Physics2D.gravity.y * rb.gravityScale * flightTime * 0.5f;
        rb.velocity = velocity;
        Destroy(gameObject, 4f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;
        if (!other.isTrigger && (blockingLayers.value & (1 << other.gameObject.layer)) != 0)
        {
            hasHit = true;
            Destroy(gameObject);
            return;
        }


        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();

        if (player != null)
        {
            hasHit = true;
            player.TakeDamage(Mathf.RoundToInt(damage));
            Destroy(gameObject);
        }
    }
}
