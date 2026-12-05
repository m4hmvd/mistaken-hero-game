#if UNITY_EDITOR
using EinabMan.Core;
using EinabMan.Items;
using EinabMan.Player;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class Level01FinalPolish
{
    private const string ScenePath = "Assets/Scenes/Level01.unity";
    private const string PixelFontPath = "Assets/UI/Fonts/VT323 SDF.asset";
    private const string PixelFontSource = "Assets/UI/Fonts/VT323-Regular.ttf";

    [MenuItem("Tools/Einab/Final Polish Level 01")]
    public static void PolishMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Level01FinalPolish] Exit Play Mode first.");
            return;
        }

        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            Debug.LogWarning("[Level01FinalPolish] Open Level01 first.");
            return;
        }

        ApplyPolish();
    }

    private static bool ApplyPolish()
    {
        try
        {
            Scene scene = SceneManager.GetActiveScene();
            TMP_FontAsset pixelFont = EnsurePixelFont();
            FixPlayer(scene);
            FixCharacters(scene);
            FixDialogue(scene, pixelFont);
            FixCompletion(scene, pixelFont);
            FixPause(scene, pixelFont);
            FixCheckpoints(scene);
            AddJujubeBunches(scene);
            FixShopkeeper(scene);
            FixTransition(scene);
            AddExitCorridor(scene);
            AddAsfourLanding();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Level01FinalPolish] Level 01 final polish applied.");
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[Level01FinalPolish] Failed: " + exception);
            return false;
        }
    }

    private static TMP_FontAsset EnsurePixelFont()
    {
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontPath);
        if (existing) return existing;

        Font source = AssetDatabase.LoadAssetAtPath<Font>(PixelFontSource);
        if (!source) return null;

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, true);

        if (!fontAsset) return null;

        fontAsset.name = "VT323 SDF";
        AssetDatabase.CreateAsset(fontAsset, PixelFontPath);

        if (fontAsset.atlasTextures != null)
        {
            foreach (Texture2D texture in fontAsset.atlasTextures)
            {
                if (!texture) continue;
                texture.name = "VT323 Atlas";
                AssetDatabase.AddObjectToAsset(texture, fontAsset);
            }
        }

        if (fontAsset.material)
        {
            fontAsset.material.name = "VT323 Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
        }

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(PixelFontPath);
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontPath);
    }

    private static void FixPlayer(Scene scene)
    {
        PlayerController controller = Object.FindObjectOfType<PlayerController>();
        if (!controller || controller.gameObject.scene != scene) return;

        controller.jumpHeight = 9.2f;
        controller.transform.position = new Vector3(controller.transform.position.x, -1.585f, 0f);

        BoxCollider2D box = controller.GetComponent<BoxCollider2D>();
        if (box)
        {
            box.offset = new Vector2(box.offset.x, 0.813f);
            box.sharedMaterial = FrictionlessMaterial();
        }
    }

    private static PhysicsMaterial2D FrictionlessMaterial()
    {
        const string path = "Assets/Materials/PlayerFrictionless.physicsMaterial2D";
        PhysicsMaterial2D material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (!material)
        {
            material = new PhysicsMaterial2D
            {
                name = "Player Frictionless",
                friction = 0f,
                bounciness = 0f
            };
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.friction = 0f;
            material.bounciness = 0f;
            EditorUtility.SetDirty(material);
        }

        return material;
    }

    private static void FixCharacters(Scene scene)
    {
        MoveCharacter("Dr. Bayram", scene, -1.585f);
        MoveCharacter("Shafiqa", scene, -1.585f);
        MoveCharacter("Shopkeeper", scene, -1.585f);

        MoveThug("Street Thug 1", scene);
        MoveThug("Street Thug 2", scene);
    }

    private static void MoveCharacter(string name, Scene scene, float y)
    {
        GameObject character = GameObject.Find(name);
        if (!character || character.scene != scene) return;
        character.transform.position = new Vector3(character.transform.position.x, y, 0f);
    }

    private static void MoveThug(string name, Scene scene)
    {
        GameObject thug = GameObject.Find(name);
        if (!thug || thug.scene != scene) return;

        thug.transform.position = new Vector3(thug.transform.position.x, -1.585f, 0f);
        BoxCollider2D box = thug.GetComponent<BoxCollider2D>();
        if (box)
        {
            box.offset = new Vector2(box.offset.x, 0.785f);
        }
    }

    private static void FixDialogue(Scene scene, TMP_FontAsset pixelFont)
    {
        GameObject canvas = GameObject.Find("DialogueCanvas");
        if (!canvas || canvas.scene != scene) return;

        Transform boxTransform = FindDeep(canvas.transform, "DialogueBox");
        if (!boxTransform) return;

        RectTransform box = boxTransform.GetComponent<RectTransform>();
        if (box)
        {
            box.anchorMin = new Vector2(0.5f, 0.5f);
            box.anchorMax = new Vector2(0.5f, 0.5f);
            box.pivot = new Vector2(0.5f, 0f);
            box.anchoredPosition = new Vector2(0f, 0f);
            box.sizeDelta = new Vector2(560f, 170f);
        }

        Image background = boxTransform.GetComponent<Image>();
        if (background)
        {
            background.sprite = LoadFrame("Assets/UI/Sprites/Level 01/Dialogue Bubble.png", 16f);
            background.type = Image.Type.Sliced;
            background.color = Color.white;
            background.raycastTarget = false;
        }

        Transform plum = FindDeep(boxTransform, "Plum backdrop");
        if (plum) plum.gameObject.SetActive(false);

        Transform brass = FindDeep(boxTransform, "Brass accent");
        if (brass) brass.gameObject.SetActive(false);

        Transform footer = FindDeep(boxTransform, "Footer rule");
        if (footer) footer.gameObject.SetActive(false);

        Transform header = FindDeep(boxTransform, "Speaker header");
        if (header)
        {
            RectTransform headerRect = header.GetComponent<RectTransform>();
            if (headerRect)
            {
                headerRect.anchorMin = new Vector2(0f, 1f);
                headerRect.anchorMax = new Vector2(1f, 1f);
                headerRect.pivot = new Vector2(0.5f, 1f);
                headerRect.anchoredPosition = new Vector2(0f, -8f);
                headerRect.sizeDelta = new Vector2(-32f, 46f);
            }

            Image headerImage = header.GetComponent<Image>();
            if (headerImage) headerImage.color = new Color(0.11f, 0.075f, 0.15f, 0.92f);
        }

        Transform oldPortrait = FindDeep(boxTransform, "Portrait");
        if (oldPortrait) Object.DestroyImmediate(oldPortrait.gameObject);

        Transform line = FindDeep(boxTransform, "LineText");
        if (line)
        {
            RectTransform lineRect = line.GetComponent<RectTransform>();
            if (lineRect)
            {
                lineRect.anchorMin = new Vector2(0f, 1f);
                lineRect.anchorMax = new Vector2(1f, 1f);
                lineRect.pivot = new Vector2(0.5f, 1f);
                lineRect.offsetMin = new Vector2(24f, lineRect.offsetMin.y);
                lineRect.offsetMax = new Vector2(-24f, lineRect.offsetMax.y);
                lineRect.anchoredPosition = new Vector2(0f, -58f);
                lineRect.sizeDelta = new Vector2(-48f, 96f);
            }

            TMP_Text lineText = line.GetComponent<TMP_Text>();
            if (lineText)
            {
                lineText.fontSize = 28f;
                lineText.enableWordWrapping = true;
                lineText.overflowMode = TextOverflowModes.Overflow;
                lineText.lineSpacing = 0.94f;
                lineText.color = new Color(0.95f, 0.91f, 1f);
                if (pixelFont) lineText.font = pixelFont;
            }
        }

        Transform name = FindDeep(boxTransform, "NameText");
        if (name)
        {
            RectTransform nameRect = name.GetComponent<RectTransform>();
            if (nameRect)
            {
                nameRect.anchorMin = new Vector2(0f, 1f);
                nameRect.anchorMax = new Vector2(1f, 1f);
                nameRect.pivot = new Vector2(0.5f, 1f);
                nameRect.offsetMin = new Vector2(24f, nameRect.offsetMin.y);
                nameRect.offsetMax = new Vector2(-24f, nameRect.offsetMax.y);
                nameRect.anchoredPosition = new Vector2(0f, -13f);
                nameRect.sizeDelta = new Vector2(-48f, 36f);
            }

            TMP_Text nameText = name.GetComponent<TMP_Text>();
            if (nameText)
            {
                nameText.fontSize = 34f;
                nameText.color = new Color(1f, 0.82f, 0.34f);
                if (pixelFont) nameText.font = pixelFont;
            }
        }

        Transform progress = FindDeep(boxTransform, "Line progress");
        if (progress)
        {
            RectTransform progressRect = progress.GetComponent<RectTransform>();
            if (progressRect)
            {
                progressRect.anchorMin = new Vector2(0f, 0f);
                progressRect.anchorMax = new Vector2(0f, 0f);
                progressRect.pivot = new Vector2(0f, 0f);
                progressRect.anchoredPosition = new Vector2(28f, 14f);
                progressRect.sizeDelta = new Vector2(110f, 24f);
            }

            TMP_Text progressText = progress.GetComponent<TMP_Text>();
            if (progressText)
            {
                progressText.fontSize = 22f;
                progressText.color = new Color(0.76f, 0.65f, 0.82f);
                if (pixelFont) progressText.font = pixelFont;
            }
        }

        Transform prompt = FindDeep(boxTransform, "E prompt");
        if (prompt)
        {
            RectTransform promptRect = prompt.GetComponent<RectTransform>();
            if (promptRect)
            {
                promptRect.anchorMin = new Vector2(1f, 0f);
                promptRect.anchorMax = new Vector2(1f, 0f);
                promptRect.pivot = new Vector2(1f, 0f);
                promptRect.anchoredPosition = new Vector2(-16f, 12f);
                promptRect.sizeDelta = new Vector2(176f, 38f);
            }

            Transform promptText = FindDeep(prompt, "Prompt action");
            if (promptText)
            {
                RectTransform promptTextRect = promptText.GetComponent<RectTransform>();
                if (promptTextRect)
                {
                    promptTextRect.anchoredPosition = new Vector2(14f, 0f);
                    promptTextRect.sizeDelta = new Vector2(-58f, 0f);
                }

                TMP_Text promptLabel = promptText.GetComponent<TMP_Text>();
                if (promptLabel)
                {
                    promptLabel.fontSize = 21f;
                    if (pixelFont) promptLabel.font = pixelFont;
                }
            }
        }

        Transform oldTail = FindDeep(boxTransform, "Dialogue Tail");
        if (oldTail) Object.DestroyImmediate(oldTail.gameObject);

        GameObject tailObject = new GameObject("Dialogue Tail", typeof(RectTransform), typeof(Image));
        tailObject.transform.SetParent(boxTransform, false);
        RectTransform tailRect = tailObject.GetComponent<RectTransform>();
        tailRect.anchorMin = new Vector2(0.5f, 0f);
        tailRect.anchorMax = new Vector2(0.5f, 0f);
        tailRect.pivot = new Vector2(0.5f, 1f);
        tailRect.anchoredPosition = new Vector2(0f, -2f);
        tailRect.sizeDelta = new Vector2(32f, 24f);

        Image tailImage = tailObject.GetComponent<Image>();
        tailImage.sprite = LoadFrame("Assets/UI/Sprites/Level 01/Dialogue Tail.png", 0f);
        tailImage.color = Color.white;
        tailImage.raycastTarget = false;
        tailObject.transform.SetAsFirstSibling();

        DialogueManager dialogue = Object.FindObjectOfType<DialogueManager>(true);
        if (dialogue)
        {
            dialogue.dialogueBox = boxTransform.gameObject;
            dialogue.dialogueRect = box;
            dialogue.bubbleTail = tailRect;
            dialogue.portraitImage = null;
            dialogue.bubbleWidth = 560f;
            dialogue.bubbleMinHeight = 150f;
            dialogue.bubbleMaxHeight = 210f;

            Level1Manager manager = Object.FindObjectOfType<Level1Manager>(true);
            if (manager)
            {
                manager.asfourPortrait = LoadSprite("Assets/Characters/Asfour/Sprites/Asfour_Idle.png", "Idle_0");
                manager.bayramPortrait = LoadSprite("Assets/Characters/DrBayram/Animations/idle/dr-bayram-idle.png");
                manager.einabPortrait = LoadSprite("Assets/Characters/EinabMan/Animation/Idle/Einab-Man-Idle.png");
                manager.shopkeeperPortrait = LoadSprite("Assets/Characters/Level 01/Shopkeeper/Shopkeeper.png", "Idle 01");
            }
        }
    }

    private static void FixCompletion(Scene scene, TMP_FontAsset pixelFont)
    {
        GameObject completeCanvas = GameObject.Find("CompleteCanvas");
        if (!completeCanvas || completeCanvas.scene != scene) return;

        Transform panel = FindDeep(completeCanvas.transform, "CompletePanel");
        if (!panel) return;

        Transform oldBorder = FindDeep(panel, "Card Border");
        if (oldBorder) Object.DestroyImmediate(oldBorder.gameObject);

        Transform cardTransform = FindDeep(panel, "Complete Card");
        GameObject cardObject;
        if (cardTransform)
        {
            cardObject = cardTransform.gameObject;
        }
        else
        {
            cardObject = new GameObject("Complete Card", typeof(RectTransform), typeof(Image));
            cardObject.transform.SetParent(panel, false);
        }

        RectTransform cardRect = cardObject.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(900f, 520f);

        Image card = cardObject.GetComponent<Image>();
        if (!card) card = cardObject.AddComponent<Image>();
        card.sprite = LoadFrame("Assets/UI/Sprites/Level 01/Level Complete Frame.png", 16f);
        card.type = Image.Type.Sliced;
        card.color = Color.white;
        card.raycastTarget = false;

        MoveToCard(panel, cardObject.transform, "Title", new Vector2(0.5f, 0.80f), new Vector2(860f, 120f));
        MoveToCard(panel, cardObject.transform, "Subtitle", new Vector2(0.5f, 0.61f), new Vector2(780f, 64f));
        MoveToCard(panel, cardObject.transform, "Stats", new Vector2(0.5f, 0.43f), new Vector2(680f, 100f));
        MoveToCard(panel, cardObject.transform, "Play Again", new Vector2(0.5f, 0.18f), new Vector2(360f, 84f));

        ApplyFont(panel, "Title", pixelFont, 96f, new Color(1f, 0.82f, 0.34f));
        ApplyFont(panel, "Subtitle", pixelFont, 36f, new Color(0.91f, 0.86f, 0.98f));
        ApplyFont(panel, "Stats", pixelFont, 36f, new Color(0.95f, 0.92f, 1f));

        Transform title = FindDeep(panel, "Title");
        if (title)
        {
            TMP_Text titleText = title.GetComponent<TMP_Text>();
            if (titleText) titleText.lineSpacing = 1f;
        }

        Transform stats = FindDeep(panel, "Stats");
        if (stats)
        {
            TMP_Text statsText = stats.GetComponent<TMP_Text>();
            if (statsText)
            {
                statsText.lineSpacing = 1.15f;
                statsText.alignment = TextAlignmentOptions.Center;
            }
        }

        Transform playAgain = FindDeep(panel, "Play Again");
        if (playAgain)
        {
            Image buttonImage = playAgain.GetComponent<Image>();
            if (buttonImage)
            {
                buttonImage.sprite = LoadFrame("Assets/UI/Sprites/Level 01/Level Complete Button.png", 12f);
                buttonImage.type = Image.Type.Sliced;
                buttonImage.color = Color.white;
            }

            ApplyFont(playAgain, "Label", pixelFont, 40f, new Color(0.13f, 0.085f, 0.17f));
        }

        Transform divider = FindDeep(panel, "Title Divider");
        if (!divider)
        {
            GameObject dividerObject = new GameObject("Title Divider", typeof(RectTransform), typeof(Image));
            dividerObject.transform.SetParent(cardObject.transform, false);
            RectTransform dividerRect = dividerObject.GetComponent<RectTransform>();
            dividerRect.anchorMin = new Vector2(0.5f, 0.5f);
            dividerRect.anchorMax = new Vector2(0.5f, 0.5f);
            dividerRect.pivot = new Vector2(0.5f, 0.5f);
            dividerRect.anchoredPosition = new Vector2(0f, 0f);
            dividerRect.sizeDelta = new Vector2(520f, 4f);
            divider = dividerObject.transform;

            Image dividerImage = dividerObject.GetComponent<Image>();
            dividerImage.color = new Color(0.95f, 0.71f, 0.29f, 0.75f);
            dividerImage.raycastTarget = false;
        }

        RectTransform dividerRect2 = divider.GetComponent<RectTransform>();
        dividerRect2.anchorMin = new Vector2(0.5f, 0.5f);
        dividerRect2.anchorMax = new Vector2(0.5f, 0.5f);
        dividerRect2.pivot = new Vector2(0.5f, 0.5f);
        dividerRect2.anchoredPosition = new Vector2(0f, 20f);
        dividerRect2.sizeDelta = new Vector2(440f, 4f);
        divider.SetAsLastSibling();
    }

    private static void MoveToCard(Transform panel, Transform card, string name, Vector2 anchor, Vector2 size)
    {
        Transform found = FindDeep(panel, name);
        if (!found) return;

        found.SetParent(card, false);
        RectTransform rect = found.GetComponent<RectTransform>();
        if (!rect) return;

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void ApplyFont(Transform root, string name, TMP_FontAsset font, float size, Color color)
    {
        if (!font) return;

        Transform found = FindDeep(root, name);
        if (!found) return;

        TMP_Text text = found.GetComponent<TMP_Text>();
        if (!text) return;

        text.font = font;
        text.fontSize = size;
        text.color = color;
    }

    private static void FixPause(Scene scene, TMP_FontAsset pixelFont)
    {
        GameObject pauseCanvas = GameObject.Find("PauseCanvas");
        if (!pauseCanvas || pauseCanvas.scene != scene) return;

        Transform panel = FindDeep(pauseCanvas.transform, "PausePanel");
        if (!panel) return;

        Image dim = panel.GetComponent<Image>();
        if (dim)
        {
            dim.color = new Color(0.025f, 0.018f, 0.04f, 0.9f);
            dim.raycastTarget = true;
        }

        Transform cardTransform = FindDeep(panel, "Pause Card");
        GameObject cardObject;
        if (cardTransform)
        {
            cardObject = cardTransform.gameObject;
        }
        else
        {
            cardObject = new GameObject("Pause Card", typeof(RectTransform), typeof(Image));
            cardObject.transform.SetParent(panel, false);
        }

        RectTransform cardRect = cardObject.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(620f, 380f);

        Image card = cardObject.GetComponent<Image>();
        if (!card) card = cardObject.AddComponent<Image>();
        card.sprite = LoadFrame("Assets/UI/Sprites/Level 01/Level Complete Frame.png", 16f);
        card.type = Image.Type.Sliced;
        card.color = Color.white;
        card.raycastTarget = false;

        MoveToCard(panel, cardObject.transform, "Title", new Vector2(0.5f, 0.69f), new Vector2(560f, 110f));
        MoveToCard(panel, cardObject.transform, "Hint", new Vector2(0.5f, 0.34f), new Vector2(560f, 70f));

        ApplyFont(panel, "Title", pixelFont, 88f, new Color(1f, 0.82f, 0.34f));
        ApplyFont(panel, "Hint", pixelFont, 32f, new Color(0.91f, 0.86f, 0.98f));

        Transform divider = FindDeep(panel, "Pause Divider");
        if (!divider)
        {
            GameObject dividerObject = new GameObject("Pause Divider", typeof(RectTransform), typeof(Image));
            dividerObject.transform.SetParent(cardObject.transform, false);
            divider = dividerObject.transform;

            Image dividerImage = dividerObject.GetComponent<Image>();
            dividerImage.color = new Color(0.95f, 0.71f, 0.29f, 0.75f);
            dividerImage.raycastTarget = false;
        }

        RectTransform dividerRect = divider.GetComponent<RectTransform>();
        dividerRect.anchorMin = new Vector2(0.5f, 0.5f);
        dividerRect.anchorMax = new Vector2(0.5f, 0.5f);
        dividerRect.pivot = new Vector2(0.5f, 0.5f);
        dividerRect.anchoredPosition = new Vector2(0f, 12f);
        dividerRect.sizeDelta = new Vector2(360f, 4f);
        divider.SetAsLastSibling();
    }

    private static void FixCheckpoints(Scene scene)
    {
        GameObject checkpoint = GameObject.Find("Checkpoint Beacon");
        if (!checkpoint || checkpoint.scene != scene) return;

        Sprite spark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        AudioClip sound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Level 01/Checkpoint.wav");

        CheckpointEffect effect = checkpoint.GetComponent<CheckpointEffect>();
        if (!effect) effect = checkpoint.AddComponent<CheckpointEffect>();
        effect.sparkSprite = spark;
        effect.sound = sound;

        if (!GameObject.Find("Checkpoint Beacon 2"))
        {
            GameObject second = Object.Instantiate(checkpoint, checkpoint.transform.parent);
            second.name = "Checkpoint Beacon 2";
            second.transform.position = new Vector3(49.5f, checkpoint.transform.position.y, 0f);
        }
    }

    private static void AddJujubeBunches(Scene scene)
    {
        GameObject jujube = GameObject.Find("Optional Jujube Bunch");
        if (!jujube || jujube.scene != scene) return;

        if (!GameObject.Find("Optional Jujube Bunch Awning"))
        {
            GameObject awning = Object.Instantiate(jujube, jujube.transform.parent);
            awning.name = "Optional Jujube Bunch Awning";
            awning.transform.position = new Vector3(28.2f, 1f, 0f);
        }

        if (!GameObject.Find("Optional Jujube Bunch Balcony"))
        {
            GameObject balcony = Object.Instantiate(jujube, jujube.transform.parent);
            balcony.name = "Optional Jujube Bunch Balcony";
            balcony.transform.position = new Vector3(31.2f, 1.95f, 0f);
        }
    }

    private static void FixShopkeeper(Scene scene)
    {
        GameObject shopkeeper = GameObject.Find("Shopkeeper");
        if (!shopkeeper || shopkeeper.scene != scene) return;

        shopkeeper.transform.position = new Vector3(51f, -1.585f, 0f);

        FacePlayer face = shopkeeper.GetComponent<FacePlayer>();
        if (!face) face = shopkeeper.AddComponent<FacePlayer>();
        face.spriteRenderer = shopkeeper.GetComponent<SpriteRenderer>();
        face.spriteFacesRight = true;
    }

    private static void FixTransition(Scene scene)
    {
        Level1Manager manager = Object.FindObjectOfType<Level1Manager>(true);
        if (!manager || manager.gameObject.scene != scene) return;

        GameObject canvasObject = GameObject.Find("TransitionCanvas");
        if (!canvasObject)
        {
            canvasObject = new GameObject("TransitionCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup));
            canvasObject.transform.SetParent(GameObject.Find("UI")?.transform, false);

            GameObject fill = new GameObject("Transition Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(canvasObject.transform, false);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image fillImage = fill.GetComponent<Image>();
            fillImage.color = new Color(0.17f, 0.03f, 0.24f, 1f);
            fillImage.raycastTarget = false;
        }

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
        }

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        if (!scaler) scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        CanvasGroup group = canvasObject.GetComponent<CanvasGroup>();
        if (!group) group = canvasObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        canvasObject.SetActive(false);

        manager.transitionPanel = group;
        manager.cameraFollow = Object.FindObjectOfType<CameraFollow>();

        DeadlyDrop drop = Object.FindObjectOfType<DeadlyDrop>(true);
        if (drop) drop.manager = manager;
    }

    private static void AddExitCorridor(Scene scene)
    {
        GameObject corridor = GameObject.Find("Lab Exit Corridor");
        if (corridor && corridor.scene != scene) return;

        if (!corridor)
        {
            corridor = new GameObject("Lab Exit Corridor", typeof(SpriteRenderer));
            corridor.transform.SetParent(GameObject.Find("Gameplay")?.transform, false);
        }

        corridor.transform.position = new Vector3(17.3f, 3.45f, 0f);

        SpriteRenderer renderer = corridor.GetComponent<SpriteRenderer>();
        if (!renderer) renderer = corridor.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadPointSprite("Assets/Environment/Props/Level 01/Lab Exit Corridor.png", 32f);
        renderer.color = Color.white;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 9;

        foreach (BoxCollider2D old in corridor.GetComponents<BoxCollider2D>())
            Object.DestroyImmediate(old);
    }

    private static Sprite LoadPointSprite(string path, float pixelsPerUnit)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
        }

        if (importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = Vector4.zero;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void AddAsfourLanding()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            "Assets/Characters/Asfour/Animations/Asfour_Level1.controller");
        if (!controller) return;

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState jump = null;
        AnimatorState run = null;
        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == "Jump") jump = child.state;
            if (child.state.name == "Run") run = child.state;
        }

        if (!jump || !run) return;

        foreach (AnimatorStateTransition transition in jump.transitions)
        {
            if (transition.destinationState == run) return;
        }

        AnimatorStateTransition landing = jump.AddTransition(run);
        landing.AddCondition(AnimatorConditionMode.If, 0f, "GroundAnimation");
        landing.AddCondition(AnimatorConditionMode.Greater, 0.1f, "SpeedAnimation");
        landing.hasExitTime = false;
        landing.duration = 0f;
        EditorUtility.SetDirty(controller);
    }

    private static Sprite LoadFrame(string path, float border)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            importer = AssetImporter.GetAtPath(path) as TextureImporter;
        }

        if (importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (!root) return null;

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == name) return child;
        }

        return null;
    }

    private static Sprite LoadSprite(string path, string namePart = null)
    {
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite && (string.IsNullOrEmpty(namePart) || sprite.name.Contains(namePart)))
                return sprite;
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif


