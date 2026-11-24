using System.Collections;
using EinabMan.UI;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

[System.Serializable]
public class DialogueLine
{
    public string speaker;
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
    public TMP_Text nameText;
    public TMP_Text lineText;
    [SerializeField] private TMP_Text advanceText;
    [SerializeField] private TMP_Text lineProgress;
    public float typingSpeed = 0.03f;

    public string playerMovementScript = "PlayerController";
    public string playerIdleState = "Idle";       // name of Einab Man's idle box
    public string playerRunParameter = "Speed";   // name of his running parameter
    public Animator salmaAnimator;

    public UnityEvent onDialogueEnd;

    MonoBehaviour playerMovement;
    Rigidbody2D playerRb;
    Animator playerAnim;
    EinabHud hud;
    int currentLine = 0;
    bool isPlaying = false;
    bool isTyping = false;
    Coroutine typingRoutine;

    IEnumerator Start()
    {
        if (!advanceText) hud = FindObjectOfType<EinabHud>();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        playerMovement = player.GetComponent(playerMovementScript) as MonoBehaviour;
        playerRb = player.GetComponent<Rigidbody2D>();
        playerAnim = player.GetComponentInChildren<Animator>();

        if (playerMovement == null)
        {
            Debug.LogWarning("Couldn't find a script called '" + playerMovementScript + "' on the Player!");
        }

        if (!playOnStart) yield break;

        dialogueBox.SetActive(false);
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
        currentLine = 0;
        dialogueBox.SetActive(true);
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
        if (!isPlaying) return;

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

    void ShowLine()
    {
        nameText.text = lines[currentLine].speaker;
        if (lineProgress) lineProgress.text = $"{currentLine + 1} / {lines.Length}";

        if (typingRoutine != null) StopCoroutine(typingRoutine);
        typingRoutine = StartCoroutine(TypeLine(lines[currentLine].text));
    }

    IEnumerator TypeLine(string text)
    {
        isTyping = true;
        SetSalmaTalking(lines[currentLine].speaker == "Salma");
        if (advanceText) advanceText.text = "Skip typing";

        lineText.maxVisibleCharacters = 0;
        lineText.text = text;
        lineText.ForceMeshUpdate();

        var delay = new WaitForSeconds(typingSpeed);
        int characterCount = lineText.textInfo.characterCount;
        for (int i = 1; i <= characterCount; i++)
        {
            yield return delay;
            lineText.maxVisibleCharacters = i;
        }

        RevealLine();
    }

    void FinishTyping()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        RevealLine();
    }

    void RevealLine()
    {
        lineText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
        SetSalmaTalking(false);
        if (advanceText)
            advanceText.text = currentLine == lines.Length - 1 ? "Close" : "Continue";
    }

    void SetSalmaTalking(bool talking)
    {
        if (salmaAnimator != null) salmaAnimator.SetBool("isTalking", talking);
    }

    void EndDialogue()
    {
        if (typingRoutine != null) StopCoroutine(typingRoutine);
        isPlaying = false;
        dialogueBox.SetActive(false);
        SetSalmaTalking(false);
        if (hud) hud.HideInteraction();

        if (playerMovement != null) playerMovement.enabled = true;

        onDialogueEnd.Invoke();
    }
}
