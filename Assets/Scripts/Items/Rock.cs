using UnityEngine;
using EinabMan.Player;

public class Rock : MonoBehaviour
{
    public float damage = 1f;

    private Rigidbody2D rb;
    private bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void Launch(Vector2 velocity)
    {
        rb.velocity = velocity;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;

        PlayerHealth player = other.GetComponent<PlayerHealth>();

        if (player != null)
        {
            hasHit = true;
            player.TakeDamage(1);
            Destroy(gameObject);
        }
    }
}
