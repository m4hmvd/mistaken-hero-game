using System;
using UnityEngine;

public class Gate : MonoBehaviour
{
    public Sprite openSprite;
    public float openHeight = 3f;
    public float openSpeed = 2f;

    [SerializeField] private Sprite[] openingFrames = Array.Empty<Sprite>();
    [SerializeField, Min(0.01f)] private float openingDuration = 0.8f;

    private bool isSliding;
    private bool isAnimating;
    private bool isOpen;
    private float elapsed;
    private Vector3 openPosition;
    private Collider2D blocker;
    private SpriteRenderer spriteRenderer;

    public bool IsOpen => isOpen;

    private void Start()
    {
        blocker = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        openPosition = transform.position + new Vector3(0f, openHeight, 0f);
    }

    public void Open()
    {
        if (isOpen || isAnimating) return;

        if (spriteRenderer && openingFrames != null && openingFrames.Length > 0)
        {
            spriteRenderer.sprite = openingFrames[0];
            isAnimating = true;
            return;
        }

        if (openSprite && spriteRenderer)
            spriteRenderer.sprite = openSprite;
        else
            isSliding = true;

        UnblockPassage();
    }

    private void Update()
    {
        if (isAnimating)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / Mathf.Max(openingDuration, 0.01f);
            if (progress >= 1f)
            {
                spriteRenderer.sprite = openSprite ? openSprite : openingFrames[openingFrames.Length - 1];
                isAnimating = false;
                UnblockPassage();
                return;
            }

            int frame = Mathf.Min((int)(progress * openingFrames.Length), openingFrames.Length - 1);
            spriteRenderer.sprite = openingFrames[frame];
        }
        else if (isSliding)
        {
            transform.position = Vector3.MoveTowards(transform.position, openPosition, openSpeed * Time.deltaTime);
        }
    }

    private void UnblockPassage()
    {
        isOpen = true;
        if (blocker) blocker.enabled = false;
    }
}
