using EinabMan.Player;
using System.Collections;
using System.Collections.Generic;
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
    private bool grounded;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;
    private PlayerHealth health;
    private PlayerAbilities abilities;

    public bool IsGrounded => grounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        health = GetComponent<PlayerHealth>();
        abilities = GetComponent<PlayerAbilities>();
    }

    void Start()
    {
        if (groundCheck)
            grounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, whatIsGround);
    }

    void Update()
    {
        if (health && health.IsKnockedOut) return;
        if (abilities && abilities.IsAirPunching) return;

        float move = 0f;
        if (Input.GetKey(L)) move = -moveSpeed;
        if (Input.GetKey(R)) move = moveSpeed;

        rb.velocity = new Vector2(move, rb.velocity.y);
        if (move != 0f && sr != null) sr.flipX = move < 0f;

        if (Input.GetKeyDown(Spacebar) && grounded)
            rb.velocity = new Vector2(rb.velocity.x, jumpHeight);

        if (anim != null)
        {
            anim.SetFloat("SpeedAnimation", Mathf.Abs(rb.velocity.x));
            anim.SetBool("GroundAnimation", grounded);
        }
    }

    void LateUpdate()
    {
        grounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, whatIsGround);
    }
}
