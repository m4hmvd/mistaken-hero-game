using EinabMan.UI;
using EinabMan.Enemies;
using EinabMan.Player;
using EinabMan.Core;
using UnityEngine;

// Moves the player: walking (A/D), jumping (Space), crouching (Ctrl), landing and footstep sounds, and the walk/jump animations.
public class PlayerController : MonoBehaviour
{
    // Speeds and keys you can change in the Inspector.
    public float moveSpeed = 5f;
    public float jumpHeight = 9.5f;
    public KeyCode Spacebar = KeyCode.Space;
    public KeyCode L = KeyCode.A;
    public KeyCode R = KeyCode.D;
    public KeyCode CrouchKey = KeyCode.LeftControl;

    // How the script checks that the player is standing on the ground.
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask whatIsGround;

    [Header("Crouch")]
    [Range(0.35f, 0.9f)] public float crouchHeightFactor = 0.58f;
    [Range(0.2f, 0.9f)] public float crouchSpeedFactor = 0.45f;

    public bool blockJump;

    // Fixed movement numbers. Jump buffer and coyote time make jumps feel forgiving.
    private const float AirMoveSpeed = 6f;
    private const float JumpBuffer = 0.1f;
    private const float CoyoteTime = 0.08f;
    private const float EnemySlideTime = 0.3f;
    // Names of the animation settings this script changes.
    private static readonly int SpeedAnimation = Animator.StringToHash("SpeedAnimation");
    private static readonly int GroundAnimation = Animator.StringToHash("GroundAnimation");
    private static readonly int JumpVerticalSpeed = Animator.StringToHash("JumpVerticalSpeed");
    private static readonly int CrouchAnimation = Animator.StringToHash("Crouch");
    // What the script keeps track of between frames.
    private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[12];
    private ContactFilter2D groundFilter;
    private bool grounded;
    private float moveInput;
    private float enemySlideDirection;
    private float enemySlideUntil;
    private float jumpQueuedUntil = float.NegativeInfinity;
    private float canJumpUntil = float.NegativeInfinity;

    // The player's own parts (looked up once at start).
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

    // Sounds for jumping, landing and footsteps.
    [SerializeField] private AudioClip jumpSound;
    [SerializeField] private AudioClip landingSound;
    [SerializeField] private AudioClip footstepSound;
    private bool audioWasGrounded;
    private float nextFootstep, previousVerticalSpeed;
    // Quick yes/no answers other scripts can ask for.
    public bool IsGrounded => grounded;
    public bool IsCrouching { get; private set; }

    // Before start: find the player's parts and remember the normal (standing) hitbox size.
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

    // When this script is switched off, forget any pressed keys so the player does not keep moving.
    private void OnDisable()
    {
        moveInput = 0f;
        audioWasGrounded = false;
        enemySlideUntil = 0f;
        grounded = false;
        jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
    }

    // Every frame: read the keys (crouch, left/right, jump) and update the animation.
    private void Update()
    {
        if (GameMenus.BlocksGameplay) return;
        if ((health && health.IsKnockedOut) || (abilities && abilities.IsAirPunching)) return;

        // Hold Ctrl on the ground to crouch.
        bool wantsCrouch = CrouchKey != KeyCode.None && (Input.GetKey(CrouchKey) ||
            (CrouchKey == KeyCode.LeftControl && Input.GetKey(KeyCode.RightControl)));
        if (wantsCrouch && !IsCrouching && grounded && box)
            SetCrouch(true);
        else if (!wantsCrouch && IsCrouching)
            SetCrouch(false);

        // Left/right input, and face the way the player walks.
        moveInput = 0f;
        if (Input.GetKey(L)) moveInput = -1f;
        if (Input.GetKey(R)) moveInput = 1f;
        if (moveInput != 0f && sr != null) sr.flipX = moveInput < 0f;

        // Remember a jump press for a short moment so an early press still works.
        if (!blockJump && !IsCrouching && Input.GetKeyDown(Spacebar))
            jumpQueuedUntil = Time.time + JumpBuffer;

        if (!abilities || !abilities.IsAirPunching) UpdateAnimator();
    }

    // Every physics step: check the ground, play landing/footstep sounds, then apply walking speed and jumps.
    private void FixedUpdate()
    {
        if (!rb || (health && health.IsKnockedOut))
        {
            grounded = false;
            enemySlideUntil = 0f;
            jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
            return;
        }

        // Ground check plus landing and footstep sounds.
        grounded = HasGroundContact();
        if (abilities && abilities.IsAirPunching)
        {
            moveInput = 0f;
            jumpQueuedUntil = float.NegativeInfinity;
        }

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
        // Standing on the ground resets the "late jump" allowance.
        if (grounded)
        {
            canJumpUntil = Time.time + CoyoteTime;
            enemySlideUntil = 0f;
        }


        // Walking speed (slower when crouching), sliding off an enemy's head, and jumping.
        Vector2 velocity = rb.velocity;
        bool jumping = !blockJump && !IsCrouching && Time.time <= jumpQueuedUntil && Time.time <= canJumpUntil;
        float speed = grounded && !jumping ? moveSpeed : AirMoveSpeed;
        if (IsCrouching) speed *= crouchSpeedFactor;
        velocity.x = moveInput == 0f && !grounded ? EnemySlideSpeed() : moveInput * speed;

        // Jump: push straight up and play the jump sound.
        if (jumping)
        {
            velocity.y = jumpHeight;
            if (jumpSound && AudioManager.Instance) AudioManager.Instance.PlaySFX(jumpSound);
            grounded = false;
            jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
        }
        rb.velocity = velocity;
    }

    // True when the player's feet touch the ground (not walls or ceilings).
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

    // Lets other scripts move the hitbox's feet up or down (used for suits with different art).
    public void SetColliderFeetOffset(float feetOffset)
    {
        standOffset.y = standSize.y * 0.5f + feetOffset;
        SetCrouch(IsCrouching);
    }

    // If the player lands on an enemy's head, slide them off sideways so they do not get stuck on top.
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

    // Shrinks the hitbox to crouch, or restores it to stand (only if there is room above).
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

    // The height of the bottom of the standing hitbox.
    private float bottomOfStand()
    {
        return standOffset.y - standSize.y * 0.5f;
    }

    // True if nothing solid is in the way of standing back up.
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

    // Sends the current speed, ground and crouch state to the animator.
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
