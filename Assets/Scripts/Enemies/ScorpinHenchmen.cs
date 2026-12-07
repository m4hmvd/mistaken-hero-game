using UnityEngine;
using EinabMan.Player;

[RequireComponent(typeof(Rigidbody2D))]
public class ScorpinHenchmen : MonoBehaviour
{
    [Header("Player")]
    public Transform player;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float stopDistance = 5f;
    [SerializeField] private Vector2 rooftopBounds;

    [Header("Contact Damage")]
    public int contactDamage = 1;
    public float damageCooldown = 1f;
    private float nextDamageTime;

    [Header("Ground Detection")]
    public Transform groundCheck;
    public float groundCheckDistance = 1f;
    public float edgeCheckDistance = 0.8f;
    public float edgeCheckHeight = 0.5f;
    public LayerMask groundLayer;

    [Header("Attack")]
    public GameObject rockPrefab;
    public Transform firePoint;
    [SerializeField] private float alertRange = 8f;
    public float attackCooldown = 2f;
    public float rockSpeed = 7f;

    private Rigidbody2D rb;
    private Animator anim;
    private SpriteRenderer sprite;
    private EnemyHealth health;
    private Collider2D playerBody;

    private bool CannotAttack => !player || (health && (health.isDead || health.IsRecoveringFromHit));

    private bool isMoving;
    private bool isAttacking;
    private float nextAttackTime;
    private Vector2 aimedPosition;
    private float shotFacing;
    private bool hasFired;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        health = GetComponent<EnemyHealth>();
        if (health) health.Damaged += OnDamaged;

        if (player == null)
        {
            GameObject target =
                GameObject.FindGameObjectWithTag("Player");

            if (target != null)
                player = target.transform;
        }
        if (player) playerBody = player.GetComponent<Collider2D>();
    }

    private void OnDestroy()
    {
        if (health) health.Damaged -= OnDamaged;
    }

    private void OnDamaged(EnemyHealth enemy)
    {
        CancelInvoke();
        isAttacking = false;
        isMoving = false;
        rb.velocity = Vector2.zero;
        if (enemy.isDead) rb.simulated = false;
        if (anim)
        {
            anim.ResetTrigger("AimFire");
            anim.SetBool("Walk", false);
        }
    }

    void Update()
    {
        if (CannotAttack || isAttacking) return;

        float distance = Mathf.Abs(
            player.position.x - transform.position.x
        );

        float direction = Mathf.Sign(
            player.position.x - transform.position.x
        );

        if (sprite != null && direction != 0)
            sprite.flipX = direction < 0;

        if (distance > alertRange)
        {
            isMoving = false;
            anim.SetBool("Walk", false);
            return;
        }

        if (distance > stopDistance)
        {
            Vector2 checkPosition = new Vector2(
                transform.position.x + direction * edgeCheckDistance,
                transform.position.y + edgeCheckHeight
            );

            RaycastHit2D hit = Physics2D.Raycast(
                checkPosition,
                Vector2.down,
                groundCheckDistance + edgeCheckHeight,
                groundLayer
            );

            bool withinRoof = rooftopBounds.x >= rooftopBounds.y ||
                (direction < 0f ? rb.position.x > rooftopBounds.x : rb.position.x < rooftopBounds.y);
            isMoving = withinRoof && hit.collider != null;

            anim.SetBool("Walk", isMoving);

            return;
        }

        isMoving = false;
        anim.SetBool("Walk", false);

        if (Time.time >= nextAttackTime &&
            Mathf.Abs(player.position.y - transform.position.y) <= 2.25f)
        {
            Vector2 target = playerBody ? playerBody.bounds.center : player.position;
            if (firePoint && !Physics2D.Linecast(ShotOrigin(direction), target, groundLayer))
                StartAttack(target, direction);
        }
    }

    void FixedUpdate()
    {
        if (!rb.simulated) return;

        float moveX = 0f;
        if (isMoving && !isAttacking && !CannotAttack)
            moveX = Mathf.Sign(player.position.x - rb.position.x) * moveSpeed;

        if (rooftopBounds.x < rooftopBounds.y)
        {
            Vector2 position = rb.position;
            float x = Mathf.Clamp(position.x, rooftopBounds.x, rooftopBounds.y);
            if (x != position.x) rb.position = new Vector2(x, position.y);

            float nextX = Mathf.Clamp(x + moveX * Time.fixedDeltaTime, rooftopBounds.x, rooftopBounds.y);
            moveX = (nextX - x) / Time.fixedDeltaTime;
        }
        rb.velocity = new Vector2(moveX, rb.velocity.y);
    }

    void StartAttack(Vector2 target, float direction)
    {
        isAttacking = true;
        hasFired = false;
        aimedPosition = target;
        shotFacing = direction;
        if (sprite) sprite.flipX = shotFacing < 0f;
        nextAttackTime = Time.time + attackCooldown;
        anim.Play("e2-scorpion-henchman-aim-fire", 0, 0f);
        Invoke(nameof(EndAttack), .7f);
    }

    void ThrowRock()
    {
        if (!isAttacking || hasFired || CannotAttack || !rockPrefab || !firePoint) return;
        hasFired = true;

        if (!rockPrefab.TryGetComponent<Rock>(out var prefab)) return;

        Rock rock = Instantiate(prefab, ShotOrigin(shotFacing), Quaternion.identity);
        if (sprite && rock.TryGetComponent<SpriteRenderer>(out var pebble))
        {
            pebble.sortingLayerID = sprite.sortingLayerID;
            pebble.sortingOrder = sprite.sortingOrder + 1;
        }
        rock.LaunchTowards(aimedPosition, rockSpeed, groundLayer);
    }

    private Vector2 ShotOrigin(float facing)
    {
        Vector2 origin = firePoint.position;
        origin.x = transform.position.x + facing * Mathf.Abs(origin.x - transform.position.x);
        return origin;
    }

    void EndAttack()
    {
        isAttacking = false;
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (CannotAttack || !collision.gameObject.CompareTag("Player"))
            return;

        if (Time.time < nextDamageTime)
            return;
        PlayerHealth playerHealth =
            collision.gameObject.GetComponent<PlayerHealth>();

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(contactDamage);
            nextDamageTime = Time.time + damageCooldown;
        }
    }
}
