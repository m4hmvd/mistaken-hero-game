using EinabMan.UI;
using EinabMan.Enemies;
using EinabMan.Player;
using EinabMan.Core;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float jumpHeight = 9.5f;
    public KeyCode Spacebar = KeyCode.Space;
    public KeyCode L = KeyCode.A;
    public KeyCode R = KeyCode.D;
    public KeyCode CrouchKey = KeyCode.S;

    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask whatIsGround;

    [Header("Crouch")]
    [Range(0.35f, 0.9f)] public float crouchHeightFactor = 0.58f;
    [Range(0.2f, 0.9f)] public float crouchSpeedFactor = 0.45f;

    public bool blockJump;

    private const float AirMoveSpeed = 6f;
    private const float JumpBuffer = 0.1f;
    private const float CoyoteTime = 0.08f;
    private const float EnemySlideTime = 0.3f;
    private static readonly int SpeedAnimation = Animator.StringToHash("SpeedAnimation");
    private static readonly int GroundAnimation = Animator.StringToHash("GroundAnimation");
    private static readonly int JumpVerticalSpeed = Animator.StringToHash("JumpVerticalSpeed");
    private static readonly int CrouchAnimation = Animator.StringToHash("Crouch");
    private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[12];
    private ContactFilter2D groundFilter;
    private bool grounded;
    private float moveInput;
    private float enemySlideDirection;
    private float enemySlideUntil;
    private float jumpQueuedUntil = float.NegativeInfinity;
    private float canJumpUntil = float.NegativeInfinity;

    private Rigidbody2D rb;
    private Collider2D body;
    private BoxCollider2D box;
    private SpriteRenderer sr;
    private Animator anim;
    private RuntimeAnimatorController currentController;
    private bool hasJumpVerticalSpeed;
    private bool hasCrouchParameter;
    private PlayerHealth health;
    private PlayerAbilities abilities;
    private Vector2 standSize;
    private Vector2 standOffset;

    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip landingSound;
    [SerializeField] private AudioClip footstepSound;
    private bool audioWasGrounded;
    private float nextFootstep, previousVerticalSpeed;
    public bool IsGrounded => grounded;
    public bool IsCrouching { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        box = body as BoxCollider2D;
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        health = GetComponent<PlayerHealth>();
        abilities = GetComponent<PlayerAbilities>();
        groundFilter.SetLayerMask(whatIsGround);
        groundFilter.useTriggers = false;

        if (box)
        {
            standSize = box.size;
            standOffset = box.offset;
        }

        if (!jumpSound) jumpSound = Resources.Load<AudioClip>("Level1/jump");
    }

    private void OnDisable()
    {
        moveInput = 0f;
        audioWasGrounded = false;
        enemySlideUntil = 0f;
        grounded = false;
        jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
    }

    private void Update()
    {
        if (GameMenus.BlocksGameplay) return;
        if ((health && health.IsKnockedOut) || (abilities && abilities.IsAirPunching)) return;

        bool wantsCrouch = Input.GetKey(CrouchKey);
        if (wantsCrouch && !IsCrouching && grounded && box)
            SetCrouch(true);
        else if (!wantsCrouch && IsCrouching)
            SetCrouch(false);

        moveInput = 0f;
        if (Input.GetKey(L)) moveInput = -1f;
        if (Input.GetKey(R)) moveInput = 1f;
        if (moveInput != 0f && sr != null) sr.flipX = moveInput < 0f;

        if (!blockJump && !IsCrouching && Input.GetKeyDown(Spacebar))
            jumpQueuedUntil = Time.time + JumpBuffer;

        if (!abilities || !abilities.IsAirPunching) UpdateAnimator();
    }

    private void FixedUpdate()
    {
        if (!rb || (health && health.IsKnockedOut))
        {
            grounded = false;
            enemySlideUntil = 0f;
            jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
            return;
        }

        grounded = HasGroundContact();
        if (AudioManager.Instance)
        {
            if (grounded && !audioWasGrounded && previousVerticalSpeed < -1f)
                AudioManager.Instance.PlaySFX(landingSound);
            if (grounded && moveInput != 0f && Mathf.Abs(rb.velocity.x) > .2f && Time.time >= nextFootstep)
            {
                AudioManager.Instance.PlaySFX(footstepSound);
                nextFootstep = Time.time + .32f;
            }
        }
        audioWasGrounded = grounded;
        previousVerticalSpeed = rb.velocity.y;
        if (grounded)
        {
            canJumpUntil = Time.time + CoyoteTime;
            enemySlideUntil = 0f;
        }
        if (abilities && abilities.IsAirPunching)
        {
            jumpQueuedUntil = float.NegativeInfinity;
            return;
        }

        Vector2 velocity = rb.velocity;
        bool jumping = !blockJump && !IsCrouching && Time.time <= jumpQueuedUntil && Time.time <= canJumpUntil;
        float speed = grounded && !jumping ? moveSpeed : AirMoveSpeed;
        if (IsCrouching) speed *= crouchSpeedFactor;
        velocity.x = moveInput == 0f && !grounded ? EnemySlideSpeed() : moveInput * speed;

        if (jumping)
        {
            velocity.y = jumpHeight;
            if (jumpSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(jumpSound);
            grounded = false;
            jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
        }
        rb.velocity = velocity;
    }

    private bool HasGroundContact()
    {
        if (!body || rb.velocity.y > 0.1f) return false;

        float feet = body.bounds.min.y;
        int count = body.GetContacts(groundFilter, groundContacts);
        for (int i = 0; i < count; i++)
        {
            ContactPoint2D contact = groundContacts[i];
            if (contact.normal.y >= 0.65f && contact.point.y <= feet + groundCheckRadius) return true;
        }
        return false;
    }

    public void SetColliderFeetOffset(float feetOffset)
    {
        standOffset.y = standSize.y * 0.5f + feetOffset;
        SetCrouch(IsCrouching);
    }

    private float EnemySlideSpeed()
    {
        if (!body) return 0f;

        Bounds playerBounds = body.bounds;
        int count = body.GetContacts(groundContacts);
        for (int i = 0; i < count; i++)
        {
            ContactPoint2D contact = groundContacts[i];
            if (contact.normal.y <= 0f || contact.point.y > playerBounds.min.y + groundCheckRadius) continue;

            Collider2D other = contact.collider == body ? contact.otherCollider : contact.collider;
            if (!other || other.GetComponentInParent<IEnemyDamageable>() == null) continue;

            // Keep moving outward while the guard moves and the contact rolls off its capsule.
            if (Time.time >= enemySlideUntil)
                enemySlideDirection = playerBounds.center.x < other.bounds.center.x ? -1f : 1f;

            enemySlideUntil = Time.time + EnemySlideTime;
            canJumpUntil = float.NegativeInfinity;
            break;
        }
        return Time.time < enemySlideUntil ? enemySlideDirection * moveSpeed : 0f;
    }

    private void SetCrouch(bool crouch)
    {
        if (!crouch && IsCrouching && !CanStand()) return;

        IsCrouching = crouch;

        if (box)
        {
            if (crouch)
            {
                float height = standSize.y * crouchHeightFactor;
                box.size = new Vector2(standSize.x, height);
                box.offset = new Vector2(standOffset.x, bottomOfStand() + height * 0.5f);
            }
            else
            {
                box.size = standSize;
                box.offset = standOffset;
            }
        }

        if (anim && hasCrouchParameter)
            anim.SetBool(CrouchAnimation, crouch);
    }

    private float bottomOfStand()
    {
        return standOffset.y - standSize.y * 0.5f;
    }

    private bool CanStand()
    {
        if (!box) return true;
        Vector2 scale = transform.lossyScale;
        Vector2 centre = (Vector2)transform.position + Vector2.Scale(standOffset, scale);
        Vector2 size = Vector2.Scale(standSize, scale) * 0.88f;
        Collider2D[] hits = Physics2D.OverlapBoxAll(centre, size, 0f, whatIsGround);
        foreach (Collider2D hit in hits)
        {
            if (!hit || hit == body || hit.isTrigger) continue;
            if (hit.usedByEffector && body.bounds.max.y <= hit.bounds.max.y &&
                hit.TryGetComponent(out PlatformEffector2D platform) && platform.useOneWay) continue;
            return false;
        }
        return true;
    }

    private void UpdateAnimator()
    {
        if (!anim || !anim.runtimeAnimatorController || !rb) return;
        if (anim.runtimeAnimatorController != currentController)
        {
            currentController = anim.runtimeAnimatorController;
            hasJumpVerticalSpeed = false;
            hasCrouchParameter = false;
            foreach (AnimatorControllerParameter parameter in anim.parameters)
            {
                if (parameter.nameHash == JumpVerticalSpeed) hasJumpVerticalSpeed = true;
                if (parameter.nameHash == CrouchAnimation) hasCrouchParameter = true;
            }
            if (hasCrouchParameter) anim.SetBool(CrouchAnimation, IsCrouching);
        }

        anim.SetFloat(SpeedAnimation, IsCrouching ? 0f : Mathf.Abs(rb.velocity.x));
        anim.SetBool(GroundAnimation, grounded);
        if (hasJumpVerticalSpeed) anim.SetFloat(JumpVerticalSpeed, rb.velocity.y);
        if (hasCrouchParameter) anim.SetBool(CrouchAnimation, IsCrouching);
    }
}
