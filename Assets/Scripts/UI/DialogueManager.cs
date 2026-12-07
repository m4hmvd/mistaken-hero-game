using System.Collections;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
// One line of dialogue: who says it, their face picture, where they stand, their animator, and the text.
public class DialogueLine
{
    public string speaker;
    public Sprite portrait;
    public Transform speakerTransform;
    public Animator speakerAnimator;
    public float bubbleHeight = 0f;
    [TextArea(2, 4)] public string text;
}

// Shows conversations: a speech bubble that follows the speaker and types out each line. Also shows short "barks" (quick speech bubbles that disappear by themselves).
public class DialogueManager : MonoBehaviour
{
    // The lines to play (a default warehouse conversation; each level replaces these).
    public DialogueLine[] lines = new DialogueLine[]
    {
        new DialogueLine { speaker = "Asfour", text = "What is this?! Are you sure this is the place, Salma?" },
        new DialogueLine { speaker = "Salma",  text = "Yes, Asfour. Fares El Assab is hiding in here." },
        new DialogueLine { speaker = "Asfour", text = "This looks like a food warehouse! Did you send me to catch a thief or to have dinner?" },
        new DialogueLine { speaker = "Salma",  text = "Focus, Asfour! Fares has information about Tamer." },
        new DialogueLine { speaker = "Asfour", text = "Fine... but if I find anything to eat, I'm not leaving it behind!" },
    };

    // Settings you can change in the Inspector.
    public bool playOnStart = true;
    public float startDelay = 0.5f;

    public GameObject dialogueBox;
    public RectTransform dialogueRect;
    public RectTransform bubbleTail;
    public Transform speakerAnchor;
    public Image portraitImage;
    [Tooltip("Portrait used by far-away barks, such as Dr. Bayram on the communicator.")]
    public Sprite farSpeakerPortrait;
    [Tooltip("Show the line portrait only when the speaker is at least this far from the player. 0 = always.")]
    public float portraitFarDistance = 0f;
    [Tooltip("Pixels to move the name and line text right when the portrait is visible.")]
    public float portraitTextInset = 0f;
    public TMP_Text nameText;
    public TMP_Text lineText;
    [SerializeField] private TMP_Text advanceText;
    [SerializeField] private TMP_Text lineProgress;
    public float typingSpeed = 0.03f;

    // Settings for the bubble that follows the speaker.
    [Header("Bubble tracking")]
    public Camera worldCamera;
    public float bubbleGap = 0.18f;
    public float bubbleScreenMargin = 14f;
    public float bubblePixelLift = 8f;
    public float bubbleWidth = 560f;
    public float bubbleMinHeight = 150f;
    public float bubbleMaxHeight = 210f;

    // Settings for quick barks.
    [Header("Barks")]
    [SerializeField] private Sprite barkFrame;
    public float barkWidth = 430f;
    public float barkHeight = 92f;
    public float barkDuration = 2.3f;

    // How to find and freeze the player during dialogue.
    public string playerMovementScript = "PlayerController";
    public string playerIdleState = "Idle";       // name of Einab Man's idle box
    public string playerRunParameter = "Speed";   // name of his running parameter
    public Animator salmaAnimator;

    // Event other scripts can listen to: the conversation finished.
    public UnityEvent onDialogueEnd;

    // What the dialogue system keeps track of.
    MonoBehaviour playerMovement;
    Rigidbody2D playerRb;
    Animator playerAnim;
    EinabHud hud;
    Canvas canvas;
    RectTransform canvasRect;
    Transform activeSpeaker;
    Animator talkingAnimator;
    int dialogueStartFrame;
    float activeBubbleOffset;
    GameObject barkObject;
    RectTransform barkRect;
    RectTransform barkTail;
    TMP_Text barkText;
    Image barkPortrait;
    CanvasGroup barkGroup;
    Transform barkTarget;
    Coroutine barkRoutine;
    int currentLine = 0;
    bool isPlaying = false;
    bool isTyping = false;
    Coroutine typingRoutine;
    Vector2 nameTextBasePos, lineTextBasePos, nameTextBaseSize, lineTextBaseSize;
    bool textBaseCaptured;

    // True while a conversation is on screen.
    public bool IsPlaying => isPlaying;

    // At start: find the player and the bubble's canvas, hide the box, and (if set) start the conversation after a short delay.
    IEnumerator Start()
    {
        if (!hud && (dialogueRect || !advanceText)) hud = FindObjectOfType<EinabHud>();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (!player)
        {
            Debug.LogError("DialogueManager could not find a GameObject tagged Player.");
            yield break;
        }

        playerMovement = player.GetComponent(playerMovementScript) as MonoBehaviour;
        playerRb = player.GetComponent<Rigidbody2D>();
        playerAnim = player.GetComponentInChildren<Animator>();

        if (playerMovement == null)
        {
            Debug.LogWarning("Couldn't find a script called '" + playerMovementScript + "' on the Player!");
        }

        // A Dialogue Rect assigned in the Inspector opts into speaker tracking.
        if (dialogueRect)
        {
            canvas = dialogueRect.GetComponentInParent<Canvas>();
            if (canvas) canvasRect = canvas.transform as RectTransform;
            if (!worldCamera) worldCamera = Camera.main;
            if (!speakerAnchor) speakerAnchor = player.transform;
        }

        if (dialogueBox) dialogueBox.SetActive(false);

        if (!playOnStart) yield break;

        yield return new WaitForSeconds(startDelay);
        StartDialogue();
    }

    // Starts the conversation from the first line and freezes the player.
    public void StartDialogue()
    {
        if (isPlaying) return;

        if (lines.Length == 0)
        {
            Debug.LogWarning("No dialogue lines! Fill them in on " + name);
            return;
        }

        if (barkRoutine != null)
        {
            StopCoroutine(barkRoutine);
            barkRoutine = null;
        }
        if (barkObject) barkObject.SetActive(false);

        isPlaying = true;
        dialogueStartFrame = Time.frameCount;
        currentLine = 0;
        if (dialogueBox) dialogueBox.SetActive(true);
        if (hud) hud.ShowInteraction("Continue dialogue");

        if (playerMovement != null) playerMovement.enabled = false;
        if (playerRb != null) playerRb.velocity = new Vector2(0, playerRb.velocity.y);
        ForcePlayerIdle();

        ShowLine();
    }

    // Makes the player stand still in the idle pose.
    void ForcePlayerIdle()
    {
        if (playerAnim == null) return;

        foreach (AnimatorControllerParameter p in playerAnim.parameters)
        {
            if (p.name != playerRunParameter) continue;

            if (p.type == AnimatorControllerParameterType.Float) playerAnim.SetFloat(p.name, 0f);
            if (p.type == AnimatorControllerParameterType.Bool) playerAnim.SetBool(p.name, false);
            if (p.type == AnimatorControllerParameterType.Int) playerAnim.SetInteger(p.name, 0);
        }

        playerAnim.Play(playerIdleState);
    }

    // Every frame during a conversation: E, Enter or a click finishes the typing, or moves to the next line.
    void Update()
    {
        if (!isPlaying || GameMenus.BlocksGameplay || dialogueStartFrame == Time.frameCount) return;

        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
        {
            if (isTyping)
            {
                FinishTyping();
                return;
            }

            currentLine++;

            if (currentLine < lines.Length)
            {
                ShowLine();
            }
            else
            {
                EndDialogue();
            }
        }
    }

    // After everything moves: keep bubbles above their speakers.
    void LateUpdate()
    {
        if (barkObject && barkObject.activeSelf) UpdateBarkPosition();

        if (!isPlaying || !dialogueBox || !dialogueBox.activeSelf) return;
        UpdateBubblePosition();
    }

    // Shows a quick speech bubble above someone that disappears by itself.
    public void ShowBark(Transform speaker, string text, Color color, float duration = -1f, bool compact = false)
    {
        if (!speaker || string.IsNullOrWhiteSpace(text)) return;
        if (isPlaying) return;

        EnsureBarkBubble();
        if (!barkObject || !barkText) return;

        bool farBayram = !compact && farSpeakerPortrait && speaker.name.ToLowerInvariant().Contains("bayram") &&
            (!speakerAnchor || Vector2.Distance(speaker.position, speakerAnchor.position) >= portraitFarDistance);

        if (barkPortrait)
        {
            barkPortrait.sprite = farSpeakerPortrait;
            barkPortrait.enabled = farBayram;
        }

        if (compact && !barkTail && bubbleTail)
        {
            barkTail = Instantiate(bubbleTail, barkRect, false);
            barkTail.name = "Bark Tail";
            barkTail.sizeDelta = new Vector2(20f, 14f);
        }
        if (barkTail) barkTail.gameObject.SetActive(compact);

        RectTransform barkTextRect = barkText.rectTransform;
        barkTextRect.offsetMin = compact ? new Vector2(8f, 4f) : new Vector2(farBayram ? 88f : 18f, 10f);
        barkTextRect.offsetMax = compact ? new Vector2(-8f, -4f) : new Vector2(-18f, -10f);
        barkText.fontSize = compact ? 22f : 24f;
        barkRect.sizeDelta = compact
            ? new Vector2(Mathf.Max(92f, Mathf.Ceil(barkText.GetPreferredValues(text).x) + 24f), 42f)
            : new Vector2(barkWidth, barkHeight);

        barkTarget = speaker;
        barkText.text = text;
        barkText.color = color;
        barkGroup.alpha = 1f;
        barkObject.SetActive(true);
        barkObject.transform.SetAsLastSibling();
        UpdateBarkPosition();

        if (barkRoutine != null) StopCoroutine(barkRoutine);
        barkRoutine = StartCoroutine(HideBark(duration > 0f ? duration : barkDuration));
    }

    // Creates the bark bubble the first time it is needed.
    void EnsureBarkBubble()
    {
        if (barkObject) return;

        Transform parent = dialogueBox ? dialogueBox.transform.parent : transform;
        barkObject = new GameObject("Bark Bubble", typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(Outline));
        barkObject.transform.SetParent(parent, false);
        barkObject.SetActive(false);

        barkRect = barkObject.GetComponent<RectTransform>();
        barkRect.anchorMin = new Vector2(0.5f, 0.5f);
        barkRect.anchorMax = new Vector2(0.5f, 0.5f);
        barkRect.pivot = new Vector2(0.5f, 0f);
        barkRect.sizeDelta = new Vector2(barkWidth, barkHeight);

        Image image = barkObject.GetComponent<Image>();
        image.raycastTarget = false;

        Outline border = barkObject.GetComponent<Outline>();
        if (barkFrame)
        {
            image.sprite = barkFrame;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 3.2f;
            border.enabled = false;
        }
        else
        {
            image.color = new Color(.16f, .10f, .16f, .96f);
            border.effectColor = new Color(.76f, .48f, .29f, 1f);
            border.effectDistance = new Vector2(1f, -1f);
        }

        barkGroup = barkObject.GetComponent<CanvasGroup>();
        barkGroup.alpha = 1f;
        barkGroup.blocksRaycasts = false;
        barkGroup.interactable = false;

        GameObject textObject = new GameObject("Bark Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(barkObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(18f, 10f);
        textRect.offsetMax = new Vector2(-18f, -10f);

        barkText = textObject.GetComponent<TMP_Text>();
        barkText.font = lineText ? lineText.font : TMP_Settings.defaultFontAsset;
        barkText.fontSize = 24f;
        barkText.color = Color.white;
        barkText.alignment = TextAlignmentOptions.Center;
        barkText.enableWordWrapping = true;
        barkText.overflowMode = TextOverflowModes.Overflow;
        barkText.raycastTarget = false;

        GameObject portraitObject = new GameObject("Bark Portrait", typeof(RectTransform), typeof(Image));
        portraitObject.transform.SetParent(barkObject.transform, false);
        RectTransform portraitRect = portraitObject.GetComponent<RectTransform>();
        portraitRect.anchorMin = new Vector2(0f, 0.5f);
        portraitRect.anchorMax = new Vector2(0f, 0.5f);
        portraitRect.pivot = new Vector2(0f, 0.5f);
        portraitRect.anchoredPosition = new Vector2(14f, 0f);
        portraitRect.sizeDelta = new Vector2(64f, 64f);

        barkPortrait = portraitObject.GetComponent<Image>();
        barkPortrait.preserveAspect = true;
        barkPortrait.raycastTarget = false;
        barkPortrait.enabled = false;
    }

    // Fades the bark away after a while.
    IEnumerator HideBark(float duration)
    {
        yield return new WaitForSeconds(duration);

        float elapsed = 0f;
        while (elapsed < 0.22f)
        {
            elapsed += Time.deltaTime;
            if (barkGroup) barkGroup.alpha = 1f - Mathf.Clamp01(elapsed / 0.22f);
            yield return null;
        }

        if (barkObject) barkObject.SetActive(false);
        barkRoutine = null;
    }

    // Keeps the bark bubble above its speaker on screen.
    void UpdateBarkPosition()
    {
        if (!barkRect || !barkTarget) return;

        if (!worldCamera) worldCamera = Camera.main;
        if (!canvas) canvas = barkRect.GetComponentInParent<Canvas>();
        if (!canvasRect && canvas) canvasRect = canvas.transform as RectTransform;
        if (!worldCamera || !canvasRect) return;

        SpriteRenderer renderer = barkTarget.GetComponentInChildren<SpriteRenderer>();
        float top = renderer && renderer.enabled ? renderer.bounds.max.y : barkTarget.position.y + 2f;
        bool showTail = barkTail && barkTail.gameObject.activeSelf;
        Vector3 world = new Vector3(barkTarget.position.x, top + (showTail ? 0.10f : 0.22f), 0f);
        Vector3 screen = worldCamera.WorldToScreenPoint(world);
        if (screen.z < 0f) return;

        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out local))
            return;

        Rect bounds = canvasRect.rect;
        Rect bark = barkRect.rect;
        float halfWidth = bark.width * 0.5f;
        float clampedX = Mathf.Clamp(local.x, bounds.xMin + halfWidth + bubbleScreenMargin, bounds.xMax - halfWidth - bubbleScreenMargin);
        float clampedY = Mathf.Clamp(local.y + 6f, bounds.yMin + bubbleScreenMargin, bounds.yMax - bark.height - bubbleScreenMargin);
        barkRect.position = canvasRect.TransformPoint(new Vector3(clampedX, clampedY, 0f));
        if (showTail)
        {
            float tailLimit = halfWidth - 10f;
            barkTail.anchoredPosition = new Vector2(Mathf.Clamp(local.x - clampedX, -tailLimit, tailLimit), 1f);
        }
    }

    // Shows the current line: name, line number, portrait (only for far-away speakers), then types the text.
    void ShowLine()
    {
        DialogueLine line = lines[currentLine];
        if (nameText) nameText.text = line.speaker;
        if (lineProgress) lineProgress.text = $"{currentLine + 1} / {lines.Length}";

        bool showPortrait = line.portrait != null;
        if (showPortrait && portraitFarDistance > 0f && line.speakerTransform && speakerAnchor)
        {
            showPortrait = Vector2.Distance(line.speakerTransform.position, speakerAnchor.position)
                >= portraitFarDistance;
        }

        if (portraitImage)
        {
            portraitImage.sprite = line.portrait;
            portraitImage.enabled = showPortrait;
        }

        ApplyPortraitLayout(showPortrait);

        if (dialogueRect)
        {
            activeSpeaker = ResolveSpeaker(line);
            activeBubbleOffset = line.bubbleHeight;
        }

        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeLine(line.text));
        UpdateBubblePosition();
    }

    // Moves the text to the right when a portrait is visible.
    void ApplyPortraitLayout(bool showPortrait)
    {
        if (portraitTextInset <= 0f) return;

        if (!textBaseCaptured)
        {
            if (nameText)
            {
                nameTextBasePos = nameText.rectTransform.anchoredPosition;
                nameTextBaseSize = nameText.rectTransform.sizeDelta;
            }
            if (lineText)
            {
                lineTextBasePos = lineText.rectTransform.anchoredPosition;
                lineTextBaseSize = lineText.rectTransform.sizeDelta;
            }
            textBaseCaptured = true;
        }

        ApplyInset(nameText, nameTextBasePos, nameTextBaseSize, showPortrait);
        ApplyInset(lineText, lineTextBasePos, lineTextBaseSize, showPortrait);
    }

    // Moves one text box to make room for the portrait (or puts it back).
    void ApplyInset(TMP_Text text, Vector2 basePos, Vector2 baseSize, bool show)
    {
        if (!text) return;

        RectTransform rect = text.rectTransform;
        if (show)
        {
            rect.sizeDelta = new Vector2(baseSize.x - portraitTextInset, baseSize.y);
            rect.anchoredPosition = basePos + new Vector2(portraitTextInset * 0.5f, 0f);
        }
        else
        {
            rect.sizeDelta = baseSize;
            rect.anchoredPosition = basePos;
        }
    }

    // Works out who is speaking (the line's speaker, or the player by default).
    Transform ResolveSpeaker(DialogueLine line)
    {
        if (line.speakerTransform) return line.speakerTransform;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (line.speaker == "Asfour" || line.speaker == "Einab Man" ||
            line.speaker == "Salma" || line.speaker == "Einab")
        {
            if (player) return player.transform;
        }

        GameObject named = GameObject.Find(line.speaker);
        if (named) return named.transform;

        if (speakerAnchor) return speakerAnchor;
        return player ? player.transform : null;
    }

    // Moves the bubble above the speaker, keeping it inside the screen.
    void UpdateBubblePosition()
    {
        if (!dialogueRect) return;

        if (!worldCamera) worldCamera = Camera.main;
        if (!canvas) canvas = dialogueRect.GetComponentInParent<Canvas>();
        if (!canvasRect && canvas) canvasRect = canvas.transform as RectTransform;
        if (!worldCamera || !canvasRect || !activeSpeaker)
        {
            if (bubbleTail) bubbleTail.gameObject.SetActive(false);
            return;
        }

        float top = SpeakerTop(activeSpeaker);
        Vector3 world = new Vector3(activeSpeaker.position.x, top + bubbleGap, 0f);
        Vector3 screen = worldCamera.WorldToScreenPoint(world);
        if (screen.z < 0f)
        {
            dialogueRect.gameObject.SetActive(false);
            return;
        }
        if (!dialogueRect.gameObject.activeSelf) dialogueRect.gameObject.SetActive(true);

        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out local))
            return;

        Rect rect = dialogueRect.rect;
        Rect canvasBounds = canvasRect.rect;
        float halfWidth = rect.width * 0.5f;
        float minX = canvasBounds.xMin + halfWidth + bubbleScreenMargin;
        float maxX = canvasBounds.xMax - halfWidth - bubbleScreenMargin;
        float clampedX = Mathf.Clamp(local.x, minX, maxX);

        float minY = canvasBounds.yMin + bubbleScreenMargin;
        float maxY = canvasBounds.yMax - rect.height - bubbleScreenMargin;
        float baseY = local.y + bubblePixelLift;
        float clampedY = Mathf.Clamp(baseY, minY, maxY);

        dialogueRect.anchoredPosition = new Vector2(clampedX, clampedY);
        UpdateTail(local.x, clampedX, rect, canvasBounds, clampedY);
    }

    // Points the bubble's tail at the speaker.
    void UpdateTail(float speakerX, float bubbleX, Rect bubble, Rect canvasBounds, float bubbleY)
    {
        if (!bubbleTail) return;

        bool aboveSpeaker = bubbleY >= canvasBounds.yMin + 40f;
        bubbleTail.gameObject.SetActive(aboveSpeaker);
        if (!aboveSpeaker) return;

        float tailLimit = Mathf.Max(18f, bubble.width * 0.5f - 30f);
        float tailX = Mathf.Clamp(speakerX - bubbleX, -tailLimit, tailLimit);
        RectTransform tailRect = bubbleTail;
        tailRect.anchoredPosition = new Vector2(tailX, -2f);
    }

    // The screen height of the top of the speaker's head.
    float SpeakerTop(Transform speaker)
    {
        if (activeBubbleOffset > 0f)
            return speaker.position.y + activeBubbleOffset;

        SpriteRenderer renderer = speaker.GetComponentInChildren<SpriteRenderer>();
        if (renderer && renderer.enabled)
            return renderer.bounds.max.y;

        return speaker.position.y + 1.9f;
    }

    // Types the line one letter at a time and plays the speaker's talking animation.
    IEnumerator TypeLine(string text)
    {
        if (!lineText)
        {
            isTyping = false;
            yield break;
        }

        isTyping = true;
        DialogueLine line = lines[currentLine];
        Animator animator = line.speakerAnimator;
        if (!animator && line.speaker == "Salma") animator = salmaAnimator;
        SetTalkingAnimator(animator);
        if (advanceText) advanceText.text = "Skip typing";

        lineText.maxVisibleCharacters = 0;
        lineText.text = text;
        lineText.ForceMeshUpdate();
        if (dialogueRect) FitBubble(lineText.preferredHeight);

        var delay = new WaitForSeconds(typingSpeed);
        int characterCount = lineText.textInfo.characterCount;
        for (int i = 1; i <= characterCount; i++)
        {
            yield return delay;
            lineText.maxVisibleCharacters = i;
        }

        RevealLine();
    }

    // Resizes the bubble so the text fits.
    void FitBubble(float preferredTextHeight)
    {
        if (!dialogueRect || !lineText) return;

        float textHeight = Mathf.Clamp(preferredTextHeight, 32f, bubbleMaxHeight - 110f);
        float height = Mathf.Clamp(58f + textHeight + 52f, bubbleMinHeight, bubbleMaxHeight);

        dialogueRect.sizeDelta = new Vector2(bubbleWidth, height);

        RectTransform lineRect = lineText.rectTransform;
        lineRect.sizeDelta = new Vector2(lineRect.sizeDelta.x, textHeight + 4f);

        LayoutRebuilder.ForceRebuildLayoutImmediate(dialogueRect);
        UpdateBubblePosition();
    }

    // Shows the whole line at once (skips the typing).
    void FinishTyping()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        RevealLine();
    }

    // Shows the full line and changes the button text to "Continue" or "Close".
    void RevealLine()
    {
        if (lineText) lineText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        SetTalkingAnimator(null);
        if (advanceText)
            advanceText.text = currentLine == lines.Length - 1 ? "Close" : "Continue";
    }

    // Turns the talking animation off for the old speaker and on for the new one.
    void SetTalkingAnimator(Animator animator)
    {
        if (talkingAnimator) talkingAnimator.SetBool("isTalking", false);
        talkingAnimator = animator;
        if (talkingAnimator) talkingAnimator.SetBool("isTalking", true);
    }

    // Ends the conversation: hide the box, unfreeze the player and tell listeners.
    void EndDialogue()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        isPlaying = false;
        activeSpeaker = null;
        if (dialogueBox) dialogueBox.SetActive(false);
        SetTalkingAnimator(null);
        if (hud) hud.HideInteraction();

        if (playerMovement != null) playerMovement.enabled = true;

        onDialogueEnd.Invoke();
    }
}
