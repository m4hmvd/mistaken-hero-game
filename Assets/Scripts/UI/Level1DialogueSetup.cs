using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sets up the lab introduction and its off-screen speaker portrait.
/// </summary>
public static class Level1DialogueSetup
{
    // Runs automatically when the game starts: from then on, check every scene that loads.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= Configure;
        SceneManager.sceneLoaded += Configure;
    }

    // In Level 1 only: set the background colour and, if the dialogue has no lines yet, fill in the lab intro conversation.
    private static void Configure(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "Level01") return;

        Camera camera = Camera.main;
        if (camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.09f, 0.14f, 0.24f, 1f);
        }

        DialogueManager manager = Object.FindObjectOfType<DialogueManager>();
        if (!manager || manager.lines.Length > 0) return;

        GameObject doctor = GameObject.Find("Dr. Bayram");
        GameObject shafiqa = GameObject.Find("Shafiqa");
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Transform doctorAnchor = doctor ? doctor.transform : null;
        Transform playerAnchor = player ? player.transform : null;

        manager.lines = new[]
        {
            new DialogueLine
            {
                speaker = "Dr. Bayram",
                speakerTransform = doctorAnchor,
                text = "Easy, Asfour. You're in my lab. I gave you some jujube serum after the accident."
            },
            new DialogueLine
            {
                speaker = "Shafiqa",
                speakerTransform = shafiqa ? shafiqa.transform : null,
                text = "It was only one button."
            },
            new DialogueLine
            {
                speaker = "Asfour",
                speakerTransform = playerAnchor,
                text = "What did the serum do to me?"
            },
            new DialogueLine
            {
                speaker = "Dr. Bayram",
                speakerTransform = doctorAnchor,
                text = "The serum made you stronger. Jump the cable, then press J at the dummy."
            }
        };

        manager.playOnStart = true;
        manager.startDelay = 0.6f;

        AddPortraits(manager);
    }

    // Adds Dr. Bayram's face picture to the dialogue box (shown when he is far away, like a phone call).
    private static void AddPortraits(DialogueManager manager)
    {
        if (!manager.dialogueBox) return;

        Sprite bayram = LoadPortrait("Level1/bayram");

        var go = new GameObject("Speaker Portrait", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(manager.dialogueBox.transform, false);

        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(14f, 0f);
        rect.sizeDelta = new Vector2(96f, 96f);

        var image = go.GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        manager.portraitImage = image;

        foreach (DialogueLine line in manager.lines)
        {
            if (line.speaker == "Dr. Bayram") line.portrait = bayram;
        }

        // Only show the face when Dr. Bayram is far away, like a communicator call.
        // When he is standing next to Asfour the bubble alone is enough.
        manager.farSpeakerPortrait = bayram;
        manager.portraitFarDistance = 6f;
        manager.portraitTextInset = 118f;
    }

    // Loads a portrait from Resources (as a sprite, or as a plain picture turned into a sprite).
    private static Sprite LoadPortrait(string path)
    {
        Sprite sprite = Resources.Load<Sprite>(path);
        if (sprite) return sprite;

        Texture2D texture = Resources.Load<Texture2D>(path);
        if (!texture) return null;

        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f);
    }

}
