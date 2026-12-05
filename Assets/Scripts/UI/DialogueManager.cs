using System.Collections;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class DialogueLine
{
    public string speaker;
    public Sprite portrait;
    public Transform speakerTransform;
    public Animator speakerAnimator;
    public float bubbleHeight = 0f;
    [TextArea(2, 4)] public string text;
}

public class DialogueManager : MonoBehaviour
{
    public DialogueLine[] lines = new DialogueLine[]
    {
        new DialogueLine { speaker = "Asfour", text = "What is this?! Are you sure this is the place, Salma?" },
        new DialogueLine { speaker = "Salma",  text = "Yes, Asfour. Fares El Assab is hiding in here." },
        new DialogueLine { speaker = "Asfour", text = "This looks like a food warehouse! Did you send me to catch a thief or to have dinner?" },
        new DialogueLine { speaker = "Salma",  text = "Focus, Asfour! Fares has information about Tamer." },
        new DialogueLine { speaker = "Asfour", text = "Fine... but if I find anything to eat, I'm not leaving it behind!" },
    };

    public bool playOnStart = true;
    public float startDelay = 0.5f;

    public GameObject dialogueBox;
    public RectTransform dialogueRect;
    public RectTransform bubbleTail;
    public Transform speakerAnchor;
    public Image portraitImage;
    public TMP_Text nameText;
    public TMP_Text lineText;
    [SerializeField] private TMP_Text advanceText;
    [SerializeField] private TMP_Text lineProgress;
    public float typingSpeed = 0.03f;

    [Header("Bubble tracking")]
    public Camera worldCamera;
    public float bubbleGap = 0.18f;
    public float bubbleScreenMargin = 14f;
    public float bubblePixelLift = 8f;
    public float bubbleWidth = 560f;
    public float bubbleMinHeight = 150f;
    public float bubbleMaxHeight = 210f;

    public string playerMovementScript = "PlayerController";
    public string playerIdleState = "Idle";       // name of Einab Man's idle box
    public string playerRunParameter = "Speed";   // name of his running parameter
    public Animator salmaAnimator;

    public UnityEvent onDialogueEnd;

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
    int currentLine = 0;
    bool isPlaying = false;
    bool isTyping = false;
    Coroutine typingRoutine;

    public bool IsPlaying => isPlaying;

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

    public void StartDialogue()
    {
        if (isPlaying) return;

        if (lines.Length == 0)
        {
            Debug.LogWarning("No dialogue lines! Fill them in on " + name);
            return;
        }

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

    void Update()
    {
        if (!isPlaying || Time.timeScale == 0f || dialogueStartFrame == Time.frameCount) return;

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

    void LateUpdate()
    {
        if (!isPlaying || !dialogueBox || !dialogueBox.activeSelf) return;
        UpdateBubblePosition();
    }

    void ShowLine()
    {
        DialogueLine line = lines[currentLine];
        if (nameText) nameText.text = line.speaker;
        if (lineProgress) lineProgress.text = $"{currentLine + 1} / {lines.Length}";

        if (portraitImage)
        {
            Sprite portrait = line.portrait;
            portraitImage.sprite = portrait;
            portraitImage.enabled = portrait != null;
        }

        if (dialogueRect)
        {
            activeSpeaker = ResolveSpeaker(line);
            activeBubbleOffset = line.bubbleHeight;
        }

        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeLine(line.text));
        UpdateBubblePosition();
    }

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

    float SpeakerTop(Transform speaker)
    {
        if (activeBubbleOffset > 0f)
            return speaker.position.y + activeBubbleOffset;

        SpriteRenderer renderer = speaker.GetComponentInChildren<SpriteRenderer>();
        if (renderer && renderer.enabled)
            return renderer.bounds.max.y;

        return speaker.position.y + 1.9f;
    }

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

    void FinishTyping()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        RevealLine();
    }

    void RevealLine()
    {
        if (lineText) lineText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        SetTalkingAnimator(null);
        if (advanceText)
            advanceText.text = currentLine == lines.Length - 1 ? "Close" : "Continue";
    }

    void SetTalkingAnimator(Animator animator)
    {
        if (talkingAnimator) talkingAnimator.SetBool("isTalking", false);
        talkingAnimator = animator;
        if (talkingAnimator) talkingAnimator.SetBool("isTalking", true);
    }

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
