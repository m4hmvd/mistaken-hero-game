using EinabMan.Player;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public float jumpHeight = 10f;
    public KeyCode Spacebar = KeyCode.Space;
    public KeyCode L = KeyCode.A;
    public KeyCode R = KeyCode.D;

    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask whatIsGround;

    private const float JumpBuffer = 0.1f;
    private const float CoyoteTime = 0.08f;
    private static readonly int SpeedAnimation = Animator.StringToHash("SpeedAnimation");
    private static readonly int GroundAnimation = Animator.StringToHash("GroundAnimation");
    private static readonly int JumpVerticalSpeed = Animator.StringToHash("JumpVerticalSpeed");
    private readonly ContactPoint2D[] groundContacts = new ContactPoint2D[12];
    private ContactFilter2D groundFilter;
    private bool grounded;
    private float move;
    private float jumpQueuedUntil = float.NegativeInfinity;
    private float canJumpUntil = float.NegativeInfinity;

    private Rigidbody2D rb;
    private Collider2D body;
    private SpriteRenderer sr;
    private Animator anim;
    private RuntimeAnimatorController currentController;
    private bool hasJumpVerticalSpeed;
    private PlayerHealth health;
    private PlayerAbilities abilities;

    public bool IsGrounded => grounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        body = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        health = GetComponent<PlayerHealth>();
        abilities = GetComponent<PlayerAbilities>();
        groundFilter.SetLayerMask(whatIsGround);
        groundFilter.useTriggers = false;
    }

    private void OnDisable()
    {
        move = 0f;
        grounded = false;
        jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
    }

    private void Update()
    {
        if ((health && health.IsKnockedOut) || (abilities && abilities.IsAirPunching)) return;
        move = 0f;
        if (Input.GetKey(L)) move = -moveSpeed;
        if (Input.GetKey(R)) move = moveSpeed;
        if (move != 0f && sr != null) sr.flipX = move < 0f;
        if (Input.GetKeyDown(Spacebar)) jumpQueuedUntil = Time.time + JumpBuffer;

        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        if (!rb || (health && health.IsKnockedOut))
        {
            grounded = false;
            jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
            return;
        }

        grounded = HasGroundContact();
        if (grounded) canJumpUntil = Time.time + CoyoteTime;
        if (abilities && abilities.IsAirPunching)
        {
            jumpQueuedUntil = float.NegativeInfinity;
            return;
        }

        Vector2 velocity = rb.velocity;
        velocity.x = move;
        if (Time.time <= jumpQueuedUntil && Time.time <= canJumpUntil)
        {
            velocity.y = jumpHeight;
            grounded = false;
            jumpQueuedUntil = canJumpUntil = float.NegativeInfinity;
        }
        rb.velocity = velocity;
    }

    private bool HasGroundContact()
    {
        if (!body || rb.velocity.y > 0.1f) return false;

        float feet = groundCheck ? groundCheck.position.y : body.bounds.min.y;
        int count = body.GetContacts(groundFilter, groundContacts);
        for (int i = 0; i < count; i++)
        {
            ContactPoint2D contact = groundContacts[i];
            if (Mathf.Abs(contact.normal.y) >= 0.55f && contact.point.y <= feet + groundCheckRadius) return true;
        }
        return false;
    }

    private void UpdateAnimator()
    {
        if (!anim || !anim.runtimeAnimatorController || !rb) return;
        if (anim.runtimeAnimatorController != currentController)
        {
            currentController = anim.runtimeAnimatorController;
            hasJumpVerticalSpeed = false;
            foreach (AnimatorControllerParameter parameter in anim.parameters)
                if (parameter.nameHash == JumpVerticalSpeed) hasJumpVerticalSpeed = true;
        }

        anim.SetFloat(SpeedAnimation, Mathf.Abs(rb.velocity.x));
        anim.SetBool(GroundAnimation, grounded);
        if (hasJumpVerticalSpeed) anim.SetFloat(JumpVerticalSpeed, rb.velocity.y);
    }
}
