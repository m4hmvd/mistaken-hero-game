using System;
using System.Collections;
using UnityEngine;

// Any gate, door or shutter that blocks the way until Open() is called. It can open in several ways: an animator, a swinging hinge, a rolling shutter, picture frames, or simply sliding up.
public class Gate : MonoBehaviour
{
    // Settings you can change in the Inspector (pick the opening style by filling in the matching fields).
    public Sprite openSprite;
    public float openHeight = 3f;
    public float openSpeed = 2f;
    public Animator animator;
    [SerializeField] private string openTrigger = "Open";

    [SerializeField] private Sprite[] openingFrames = Array.Empty<Sprite>();
    [SerializeField, Min(0.01f)] public float openingDuration = 0.8f;
    [SerializeField] private Transform openingHinge;
    [SerializeField] private Sprite rollingMaskSprite;
    [SerializeField] private Rect rollingWindow;

    // What the gate keeps track of.
    private bool isSliding;
    private bool isAnimating;
    private bool isOpen;
    private float elapsed;
    private Vector3 openPosition;
    private Collider2D blocker;
    private SpriteRenderer spriteRenderer;
    private Transform rollingPanel;
    private Sprite rollingSlats;
    private GameObject rollingMask;

    // True once the passage is clear.
    public bool IsOpen => isOpen;

    // Lets a level give the gate its closed and open pictures.
    public void ConfigureOpening(Sprite closed, Sprite open)
    {
        openSprite = open;
        openingFrames = new[] { closed, open };
    }

    // Lets a level give the gate a list of opening frames and how long they take.
    public void ConfigureOpening(Sprite[] frames, float duration)
    {
        if (frames == null || frames.Length == 0) return;
        openingFrames = frames;
        openSprite = frames[frames.Length - 1];
        openingDuration = Mathf.Max(0.01f, duration);
    }

    // At start: find the gate's parts and work out where "slid up" would be.
    private void Start()
    {
        blocker = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (!animator) animator = GetComponent<Animator>();
        openPosition = transform.position + Vector3.up * openHeight;
    }

    // Opens the gate using whichever style it was set up for.
    public void Open()
    {
        if (isOpen || isAnimating || isSliding) return;

        if (animator)
        {
            isAnimating = true;
            animator.SetTrigger(openTrigger);
            StartCoroutine(FinishAnimatorOpen());
            return;
        }

        if (openingHinge)
        {
            isAnimating = true;
            return;
        }

        if (spriteRenderer && spriteRenderer.sprite && openSprite && rollingMaskSprite &&
            rollingWindow.width > 0f && rollingWindow.height > 0f)
        {
            BeginRolling();
            return;
        }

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

    // Every frame: run the opening animation (hinge, rolling shutter, frames or sliding).
    private void Update()
    {
        if (animator) return;

        if (isAnimating)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / Mathf.Max(openingDuration, 0.01f);
            if (openingHinge)
            {
                AnimateHinge(progress);
                return;
            }

            if (rollingPanel)
            {
                float lift = Mathf.SmoothStep(0f, rollingWindow.height, progress);
                rollingPanel.localPosition = (Vector3)rollingWindow.min + Vector3.up * lift;
                if (progress >= 1f)
                {
                    rollingPanel.gameObject.SetActive(false);
                    rollingMask.SetActive(false);
                    Destroy(rollingPanel.gameObject);
                    Destroy(rollingMask);
                    Destroy(rollingSlats);
                    rollingPanel = null;
                    rollingSlats = null;
                    isAnimating = false;
                    UnblockPassage();
                }
                return;
            }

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
            if (transform.position == openPosition)
                isSliding = false;
        }
    }

    // Animator style: wait for the animation, then clear the passage.
    private IEnumerator FinishAnimatorOpen()
    {
        yield return new WaitForSeconds(openingDuration);
        isAnimating = false;
        UnblockPassage();
    }

    // Rolling shutter style: builds a cropped strip of slats that slides up inside a mask.
    private void BeginRolling()
    {
        rollingPanel = new GameObject("Rolling shutter slats").transform;
        rollingPanel.SetParent(transform, false);
        rollingPanel.localPosition = rollingWindow.min;
        SpriteRenderer slats = rollingPanel.gameObject.AddComponent<SpriteRenderer>();
        Sprite closed = spriteRenderer.sprite;
        float pixelsPerUnit = closed.pixelsPerUnit;
        Vector2 cropOrigin = closed.rect.position + closed.pivot + rollingWindow.min * pixelsPerUnit;
        Rect crop = new Rect(cropOrigin, rollingWindow.size * pixelsPerUnit);
        rollingSlats = Sprite.Create(closed.texture, crop, Vector2.zero, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        slats.sprite = rollingSlats;
        slats.sharedMaterial = spriteRenderer.sharedMaterial;
        slats.sortingLayerID = spriteRenderer.sortingLayerID;
        slats.sortingOrder = spriteRenderer.sortingOrder + 1;
        slats.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

        rollingMask = new GameObject("Shutter opening");
        rollingMask.transform.SetParent(transform, false);
        SpriteMask mask = rollingMask.AddComponent<SpriteMask>();
        mask.sprite = rollingMaskSprite;
        mask.isCustomRangeActive = true;
        mask.frontSortingLayerID = mask.backSortingLayerID = slats.sortingLayerID;
        mask.frontSortingOrder = slats.sortingOrder + 1;
        mask.backSortingOrder = slats.sortingOrder - 1;
        Bounds bounds = rollingMaskSprite.bounds;
        Vector3 scale = new Vector3(rollingWindow.width / bounds.size.x, rollingWindow.height / bounds.size.y, 1f);
        rollingMask.transform.localScale = scale;
        rollingMask.transform.localPosition = (Vector3)rollingWindow.center - Vector3.Scale(bounds.center, scale);

        spriteRenderer.sprite = openSprite;
        isAnimating = true;
    }

    // Clean up the made-up slats picture when the gate is removed.
    private void OnDestroy()
    {
        if (rollingSlats) Destroy(rollingSlats);
    }

    // Hinge style: swings open past 90 degrees, then settles back to 90.
    private void AnimateHinge(float progress)
    {
        const float settleAt = 0.8f;
        float angle = progress < settleAt
            ? Mathf.SmoothStep(0f, -98f, progress / settleAt)
            : Mathf.SmoothStep(-98f, -90f, (progress - settleAt) / (1f - settleAt));
        openingHinge.localRotation = Quaternion.Euler(0f, 0f, angle);

        if (progress < 1f) return;
        isAnimating = false;
        UnblockPassage();
    }

    // Marks the gate open and turns off the wall that blocks the player.
    private void UnblockPassage()
    {
        isOpen = true;
        if (blocker) blocker.enabled = false;
    }
}
