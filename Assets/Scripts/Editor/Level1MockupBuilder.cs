#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EinabMan.Core;
using EinabMan.Enemies;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Editor-only tool (Tools > Einab menu): builds the Level 1 lab scene from scratch and has several helper menu items for fixing it. It never runs in the game.
public static class Level1MockupBuilder
{
    // Where the Level 1 scene and UI prefab live, and the floor height.
    private const string LabScenePath = "Assets/Scenes/Level01.unity";
    private const string UiPrefabPath = "Assets/Prefabs/UI/Level1 UI.prefab";
    private const float GroundY = 0f;

    private static Transform world;
    private static Transform gameplay;
    private static Transform systems;
    private static Transform uiRoot;

    // Menu item: rebuilds the whole Level 1 lab scene.
    [MenuItem("Tools/Einab/Build Level 1 Lab Only")]
    public static void BuildLabOnly()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Level1Mockup] Exit Play Mode first.");
            return;
        }

        if (File.Exists(LabScenePath) && File.ReadLines(LabScenePath).Contains("  m_Name: Market Street"))
        {
            Debug.LogWarning("[Level1Mockup] The lab builder would replace the combined Level 1 scene.");
            return;
        }

        try
        {
            EnsureUiPrefab();
            BuildLabScene();
            EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            Debug.Log("[Level1Mockup] Lab scene rebuilt.");
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[Level1Mockup] " + exception);
        }
    }

    // Makes sure the Level 1 UI prefab exists.
    private static void EnsureUiPrefab()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabPath)) return;

        Scene oldScene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
        GameObject root = GameObject.Find("Level01");
        Transform ui = root ? root.transform.Find("UI") : null;
        if (!ui)
        {
            Debug.LogError("[Level1Mockup] Original Level01 UI root not found.");
            return;
        }

        EnsureFolder("Assets/Prefabs/UI");
        PrefabUtility.SaveAsPrefabAsset(ui.gameObject, UiPrefabPath);
        AssetDatabase.SaveAssets();
        Debug.Log("[Level1Mockup] Saved shared UI prefab.");
    }

    // Builds the lab: background, floor, props, characters, UI, camera and audio.
    private static void BuildLabScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject root = new GameObject("Level01");
        world = CreateChild("World", root.transform).transform;
        gameplay = CreateChild("Gameplay", root.transform).transform;
        systems = CreateChild("Systems", root.transform).transform;
        uiRoot = CreateChild("UI", root.transform).transform;

        AnimationSet civilian = CreateCivilianAnimations();
        AnimationSet hero = CreateHeroAnimations();
        GameObject player = CreatePlayer(gameplay, civilian.controller, hero.controller, civilian.idle, hero.idle);
        PlayerController controller = player.GetComponent<PlayerController>();
        PlayerAbilities abilities = player.GetComponent<PlayerAbilities>();
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        Animator animator = player.GetComponent<Animator>();
        SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();

        UiSet ui = CreateUiSet(uiRoot, player);
        CameraFollow camera = CreateCamera(systems, player);
        AudioManager audio = CreateAudioManager(systems);
        DialogueManager dialogue = CreateDialogueManager(systems, uiRoot, player, camera);
        SetHudHealthSprites(ui.hud);

        CreateSceneBackdrop("Lab Backdrop",
            "Assets/Environment/Backgrounds/Level 01/Lab Background Provided.png",
            "Assets/Environment/Backgrounds/Level 01/Lab Ceiling Fill.png",
            35.16f, 134f, new Color(0.04f, 0.06f, 0.10f));
        CreateTilemap(true);
        CreateGround("Lab Ground Left", -1f, 4.14f);
        CreateGround("Lab Ground Right", 5.63f, 35.2f);
        CreateBoundaryWalls(-0.85f, 35.45f);
        CreatePit("Lab Cable Pit", 4.88f, 1.75f, 2.6f, "Assets/Environment/Props/Level 01/Lab Pit.png");
        CreateProp("Exposed Cable Gap", "Assets/Environment/Props/Level 01/Cable Gap.png",
            world, 4.88f, -0.9f, 1f, 2, false, false);

        CreateProp("Jujube Serum Vat", "Assets/Environment/Props/Level 01/Jujube Serum Vat.png",
            world, 0.55f, GroundY, 1.15f, 4, false, false);
        CreateProp("Jujube Formula Bench", "Assets/Environment/Props/Level 01/Jujube Formula Bench.png",
            world, 5.2f, GroundY, 1.15f, 4, false, false);
        CreateProp("Jujube Formula Cabinet", "Assets/Environment/Props/Level 01/Jujube Formula Cabinet.png",
            world, 7.2f, GroundY, 1.15f, 4, false, false);
        CreateProp("Jujube Formula Board", "Assets/Environment/Props/Level 01/Jujube Formula Board.png",
            world, 8.8f, 2.05f, 1.2f, 4, false, false);
        CreateProp("Jujube Coil Machine", "Assets/Environment/Props/Level 01/Jujube Coil Machine.png",
            world, 12.8f, GroundY, 1.05f, 4, false, false);
        CreateProp("Lab Crates", "Assets/Environment/Props/Level 01/Market Crate.png",
            world, 3.0f, GroundY, 0.95f, 5, false, false);

        CreateLabNpc("Dr. Bayram", "Assets/Characters/DrBayram/Animations/idle/dr-bayram-idle.png", 3.65f, 20, true);
        CreateLabNpc("Shafiqa", "Assets/Characters/Shafiqa/Animations/idle/shafiqa-idle.png", 3.15f, 21, false);

        GameObject dummy = CreateDummy(21.1f);
        EnemyHealth dummyHealth = dummy ? dummy.GetComponent<EnemyHealth>() : null;

        GameObject suitPod = CreateSuitPod(25.95f);
        SpriteRenderer podRenderer = suitPod ? suitPod.GetComponent<SpriteRenderer>() : null;
        GameObject suitPrompt = FindDeep(suitPod ? suitPod.transform : null, "Suit Prompt")?.gameObject;

        GameObject exitShutter = CreateProp("Lab Sliding Shutter", "Assets/Environment/Props/Level 01/Lab Sliding Shutter.png",
            gameplay, 32.35f, GroundY, 1.15f, 10, false, false);
        Gate labGate = exitShutter ? exitShutter.AddComponent<Gate>() : null;
        if (labGate)
        {
            labGate.openHeight = 3.2f;
            labGate.openSpeed = 2.4f;
        }
        GameObject exitPrompt = exitShutter ? CreatePrompt("Lab Exit Prompt", exitShutter.transform, new Vector3(0f, 2.3f, 0f)) : null;
        CreateSign("Lab Exit Sign", "Assets/Environment/Props/Level 01/Sign Lab Exit.png",
            world, 32.35f, 2.95f, 0.62f, 35);
        CreateSign("Bayram Lab Sign", "Assets/Environment/Props/Level 01/Sign Bayram Lab.png",
            world, 6.0f, 5.1f, 0.7f, 35);
        CreateSign("Suit Sign", "Assets/Environment/Props/Level 01/Sign Prototype Suit.png",
            world, 25.95f, 3.5f, 0.62f, 35);
        CreateSign("Dummy Sign", "Assets/Environment/Props/Level 01/Sign Punch Me.png",
            dummy ? dummy.transform : world, new Vector3(0f, 2.0f, 0f), 0.55f, 36, true);

        GameObject wall = CreateChild("Lab Exit Wall", world);
        wall.layer = LayerMask.NameToLayer("Ground");
        wall.transform.position = new Vector3(33.7f, 1.6f, 0f);
        BoxCollider2D wallCollider = wall.AddComponent<BoxCollider2D>();
        wallCollider.size = new Vector2(0.4f, 3.2f);

        GameObject managerObject = CreateChild("Level1LabManager", systems);
        Level1LabManager manager = managerObject.AddComponent<Level1LabManager>();
        manager.player = player.transform;
        manager.controller = controller;
        manager.health = health;
        manager.abilities = abilities;
        manager.animator = animator;
        manager.playerRenderer = playerRenderer;
        manager.civilianController = civilian.controller;
        manager.heroController = hero.controller;
        manager.civilianSprite = civilian.idle;
        manager.heroSprite = hero.idle;
        manager.hud = ui.hud;
        manager.dialogue = dialogue;
        manager.hintText = ui.hintText;
        manager.hintPanel = ui.hintPanel;
        manager.pausePanel = ui.pausePanel;
        manager.transitionPanel = ui.transition;
        manager.healthTrack = LoadSprite("Assets/UI/Sprites/Level 01/Player Health Track 3.png");
        manager.healthFill = LoadSprite("Assets/UI/Sprites/Level 01/Player Health 3.png");
        manager.dummy = dummyHealth;
        manager.suitPod = suitPod ? suitPod.transform : null;
        manager.suitPodRenderer = podRenderer;
        manager.suitPodClosed = LoadSprite("Assets/Environment/Props/Level 01/Suit Pod Closed.png");
        manager.suitPodOpen = LoadSprite("Assets/Environment/Props/Level 01/Suit Pod Open.png");
        manager.suitPrompt = suitPrompt;
        manager.exitDoor = exitShutter ? exitShutter.transform : null;
        manager.exitPrompt = exitPrompt;
        manager.bayram = GameObject.Find("Dr. Bayram")?.transform;
        manager.labGate = labGate;
        manager.cameraFollow = camera;
        manager.audioManager = audio;
        manager.jumpClip = LoadAudio("Assets/Audio/SFX/Level 01/High Jump.wav");
        manager.punchClip = LoadAudio("Assets/Audio/SFX/Level 01/Basic Punch.wav");
        manager.hitClip = LoadAudio("Assets/Audio/SFX/Level 01/Hit.wav");
        manager.suitClip = LoadAudio("Assets/Audio/SFX/Level 01/Grape Formula Flash.wav");
        manager.hurtClip = LoadAudio("Assets/Audio/SFX/Level 01/Hit.wav");
        manager.knockoutClip = LoadAudio("Assets/Audio/SFX/Level 01/Knockout.wav");
        manager.fallClip = LoadAudio("Assets/Audio/SFX/Level 01/Fall.wav");

        SetPrivateObject(health, "hud", ui.hud);
        SetPrivateObject(health, "spriteRenderer", playerRenderer);
        SetPrivateInt(health, "maxHealth", 3);
        SetPrivateObject(abilities, "airPunchSprite", null);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, LabScenePath);
        AssetDatabase.SaveAssets();
    }

    // Creates the player's animations for the civilian look.
    private static AnimationSet CreateCivilianAnimations()
    {
        return new AnimationSet
        {
            controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Characters/Asfour/Civilian/Asfour Civilian.controller"),
            idle = LoadSprite("Assets/Characters/FinalAsfour/Sprites/idle.png", "FinalAsfour_idle_0")
        };
    }

    // Creates the player's animations for the hero suit.
    private static AnimationSet CreateHeroAnimations()
    {
        const string root = "Assets/Characters/EinabMan/Animation";
        return new AnimationSet
        {
            controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                root + "/EinabMan_Level1_Art.controller"),
            idle = LoadSprite(root + "/Idle/Einab-Man-Idle.png", "Idle_0")
        };
    }

    // Creates the player object with its physics, scripts and animator.
    private static GameObject CreatePlayer(Transform parent, RuntimeAnimatorController controller,
        RuntimeAnimatorController fallback, Sprite sprite, Sprite fallbackSprite)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/EinabMan.prefab");
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(1.17f, GroundY, 0f);
        player.transform.localScale = Vector3.one;

        PlayerController movement = player.GetComponent<PlayerController>();
        if (!movement) movement = player.AddComponent<PlayerController>();
        movement.moveSpeed = 5f;
        movement.Spacebar = KeyCode.Space;
        movement.L = KeyCode.A;
        movement.R = KeyCode.D;
        movement.CrouchKey = KeyCode.S;
        movement.groundCheck = player.transform.Find("groundCheck");
        movement.groundCheckRadius = 0.2f;
        movement.whatIsGround = LayerMask.GetMask("Ground");
        movement.blockJump = false;

        PlayerAbilities abilities = player.GetComponent<PlayerAbilities>();
        if (!abilities) abilities = player.AddComponent<PlayerAbilities>();
        abilities.punchDamage = 1;
        abilities.punchCooldown = 0.22f;
        abilities.attackOffset = new Vector2(0.72f, 0f);
        abilities.attackRadius = 0.62f;
        abilities.hitDelay = 0.04f;
        abilities.allowSuperPunch = false;
        abilities.allowAirDash = false;
        abilities.blockPunch = false;
        abilities.playerMovementScript = "PlayerController";

        PlayerHealth health = player.GetComponent<PlayerHealth>();
        Animator animator = player.GetComponent<Animator>();
        SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
        if (renderer)
        {
            renderer.sprite = sprite ? sprite : fallbackSprite;
            renderer.sortingLayerName = "Player";
            renderer.sortingOrder = 0;
        }
        if (animator)
            animator.runtimeAnimatorController = controller ? controller : fallback;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body)
        {
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
        return player;
    }

    private class AnimationSet
    {
        public RuntimeAnimatorController controller;
        public Sprite idle;
    }

    private class UiSet
    {
        public EinabHud hud;
        public TMP_Text hintText;
        public GameObject hintPanel;
        public GameObject pausePanel;
        public CanvasGroup transition;
    }

    // Creates the HUD and dialogue UI.
    private static UiSet CreateUiSet(Transform parent, GameObject player)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabPath);
        GameObject ui = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        ui.name = "Level1 UI";
        PrefabUtility.UnpackPrefabInstance(ui, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        PruneTransitionCanvases(ui.transform);
        EinabHud hud = ui.GetComponentInChildren<EinabHud>(true);
        if (hud)
        {
            hud.SetMaxHealth(3);
            hud.HideBoss();
        }
        HideDeep(ui.transform, "Lives");
        HideDeep(ui.transform, "Health value");
        HideDeep(ui.transform, "CompletePanel");
        HideDeep(ui.transform, "Abilities");
        ConfigureHeartRow(hud);

        GameObject hintPanel;
        TMP_Text hintText;
        CreateHintUi(parent, out hintPanel, out hintText);
        GameObject pausePanel = FindDeep(ui.transform, "PausePanel")?.gameObject;
        if (pausePanel) pausePanel.SetActive(false);
        CanvasGroup transition = FindDeep(ui.transform, "TransitionCanvas")?.GetComponent<CanvasGroup>();
        if (!transition)
        {
            GameObject canvas = CreateUiObject("TransitionCanvas", parent);
            Canvas c = canvas.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 50;
            transition = canvas.AddComponent<CanvasGroup>();
            transition.alpha = 0f;
        }
        transition.alpha = 0f;
        transition.blocksRaycasts = false;

        return new UiSet
        {
            hud = hud,
            hintText = hintText,
            hintPanel = hintPanel,
            pausePanel = pausePanel,
            transition = transition
        };
    }

    // Sets up the heart icons on the HUD.
    private static void ConfigureHeartRow(EinabHud hud)
    {
        if (!hud) return;
        Transform icon = FindDeep(hud.transform, "Health icon");
        if (!icon) return;
        Image iconImage = icon.GetComponent<Image>();
        RectTransform iconRect = icon.GetComponent<RectTransform>();
        Vector2 start = iconRect ? iconRect.anchoredPosition : Vector2.zero;
        Transform parent = icon.parent;
        Image[] hearts = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject clone = Object.Instantiate(icon.gameObject, parent);
            clone.name = "Heart " + (i + 1);
            RectTransform rect = clone.GetComponent<RectTransform>();
            if (rect) rect.anchoredPosition = start + new Vector2(i * 36f, 0f);
            Image image = clone.GetComponent<Image>();
            if (image) { image.raycastTarget = false; image.sprite = iconImage ? iconImage.sprite : null; }
            hearts[i] = image;
        }
        icon.gameObject.SetActive(false);
        HideDeep(hud.transform, "Health track");
        HideDeep(hud.transform, "Health fill");

        SerializedObject so = new SerializedObject(hud);
        SerializedProperty heartsProperty = so.FindProperty("hearts");
        if (heartsProperty != null)
        {
            heartsProperty.arraySize = hearts.Length;
            for (int i = 0; i < hearts.Length; i++)
                heartsProperty.GetArrayElementAtIndex(i).objectReferenceValue = hearts[i];
        }
        Sprite full = LoadSprite("Assets/UI/Sprites/Level 01/Heart Full.png");
        Sprite empty = LoadSprite("Assets/UI/Sprites/Level 01/Heart Empty.png");
        SerializedProperty fullProperty = so.FindProperty("heartFull");
        SerializedProperty emptyProperty = so.FindProperty("heartEmpty");
        if (fullProperty != null && full) fullProperty.objectReferenceValue = full;
        if (emptyProperty != null && empty) emptyProperty.objectReferenceValue = empty;
        so.ApplyModifiedPropertiesWithoutUndo();
        hud.SetMaxHealth(3);
    }

    // Gives the HUD its health bar pictures.
    private static void SetHudHealthSprites(EinabHud hud)
    {
        if (!hud) return;
        hud.SetHealthBarSprites(
            LoadSprite("Assets/UI/Sprites/Level 01/Player Health Track 3.png"),
            LoadSprite("Assets/UI/Sprites/Level 01/Player Health 3.png"));
    }

    // Creates the hint box at the bottom of the screen.
    private static void CreateHintUi(Transform parent, out GameObject panel, out TMP_Text text)
    {
        GameObject canvas = CreateUiObject("HintCanvas", parent);
        Canvas c = canvas.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 25;
        CanvasScaler scaler = canvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvas.AddComponent<GraphicRaycaster>();

        panel = CreateUiObject("HintPanel", canvas.transform);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.06f);
        panelRect.anchorMax = new Vector2(0.5f, 0.06f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(900f, 62f);
        panelRect.anchoredPosition = Vector2.zero;
        Image bg = panel.AddComponent<Image>();
        bg.sprite = LoadSprite("Assets/UI/Sprites/Level 01/Dialogue Bubble.png");
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.9f, 0.85f, 0.72f, 1f);
        bg.raycastTarget = false;

        GameObject textObject = CreateUiObject("Hint", panel.transform);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(24f, 8f);
        textRect.offsetMax = new Vector2(-24f, -8f);
        TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
        label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/VT323 SDF.asset");
        label.fontSize = 30f;
        label.color = new Color(1f, 0.92f, 0.72f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        text = label;
        panel.SetActive(false);
    }

    // Creates the camera that follows the player.
    private static CameraFollow CreateCamera(Transform parent, GameObject player)
    {
        GameObject cameraObject = CreateChild("Main Camera", parent);
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(8.89f, 2.5f, -10f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.10f, 0.16f, 0.16f);
        cameraObject.AddComponent<AudioListener>();
        CameraFollow follow = cameraObject.AddComponent<CameraFollow>();
        SetPrivateObject(follow, "target", player.transform);
        SetPrivateFloat(follow, "cameraSpeed", 6f);
        follow.SetBounds(new Vector2(8.89f, 2.5f), new Vector2(8.89f, 2.5f));
        follow.SnapToTarget();
        return follow;
    }

    // Creates the audio player.
    private static AudioManager CreateAudioManager(Transform parent)
    {
        GameObject obj = CreateChild("AudioManager", parent);
        AudioSource music = obj.AddComponent<AudioSource>();
        AudioSource sfx = obj.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.volume = 0.5f;
        sfx.playOnAwake = false;
        sfx.volume = 0.85f;
        AudioManager manager = obj.AddComponent<AudioManager>();
        SetPrivateObject(manager, "musicSource", music);
        SetPrivateObject(manager, "sfxSource", sfx);
        return manager;
    }

    // Creates the dialogue system and connects it to the UI and player.
    private static DialogueManager CreateDialogueManager(Transform parent, Transform ui, GameObject player, CameraFollow camera)
    {
        GameObject obj = CreateChild("DialogueManager", parent);
        DialogueManager manager = obj.AddComponent<DialogueManager>();
        manager.lines = new DialogueLine[0];
        manager.playOnStart = false;
        manager.typingSpeed = 0.03f;
        manager.playerMovementScript = "PlayerController";
        manager.playerIdleState = "Idle";
        manager.playerRunParameter = "SpeedAnimation";
        manager.worldCamera = camera ? camera.GetComponent<Camera>() : Camera.main;
        manager.speakerAnchor = player.transform;
        manager.dialogueBox = FindDeep(ui, "DialogueBox")?.gameObject;
        manager.dialogueRect = FindDeep(ui, "DialogueBox")?.GetComponent<RectTransform>();
        manager.bubbleTail = FindDeep(ui, "Dialogue Tail")?.GetComponent<RectTransform>();
        manager.nameText = FindText(ui, "NameText");
        manager.lineText = FindText(ui, "LineText");
        SetPrivateObject(manager, "advanceText", FindText(ui, "Prompt action") ?? FindText(ui, "E prompt"));
        SetPrivateObject(manager, "lineProgress", FindText(ui, "Line progress"));
        if (manager.dialogueBox) manager.dialogueBox.SetActive(false);
        return manager;
    }

    // Creates a background picture that fills the scene.
    private static void CreateSceneBackdrop(string name, string stripPath, string fillPath,
        float levelWidth, float groundLinePx, Color cameraColor)
    {
        if (Camera.main)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = cameraColor;
        }

        Sprite fill = LoadBackgroundSprite(fillPath);
        if (fill)
        {
            GameObject fillObject = CreateChild(name + " Fill", world);
            fillObject.transform.position = new Vector3(levelWidth * 0.5f, 2.5f, 0f);
            fillObject.transform.localScale = new Vector3(levelWidth / fill.bounds.size.x,
                10f / fill.bounds.size.y, 1f);
            SpriteRenderer fillRenderer = fillObject.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = fill;
            fillRenderer.sortingLayerName = "Default";
            fillRenderer.sortingOrder = -30;
        }

        Sprite strip = LoadBackgroundSprite(stripPath);
        if (!strip) return;
        const float scale = 2.5f;
        float bottom = -(167f - groundLinePx) / 64f * scale;
        GameObject obj = CreateChild(name, world);
        obj.transform.position = new Vector3(levelWidth * 0.5f,
            bottom + strip.bounds.size.y * scale * 0.5f, 0f);
        obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = strip;
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = -25;
    }

    // Creates a pit (a hole in the floor) with its picture.
    private static void CreatePit(string name, float x, float width, float depth, string spritePath)
    {
        GameObject pit = CreateChild(name, world);
        pit.transform.position = new Vector3(x, -depth * 0.5f + 0.02f, 0f);
        Sprite square = EnsureSpriteImport(spritePath, 64f, false);
        SpriteRenderer renderer = pit.AddComponent<SpriteRenderer>();
        renderer.sprite = square;
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = -10;
        if (square)
            pit.transform.localScale = new Vector3(width / square.bounds.size.x,
                depth / square.bounds.size.y, 1f);
    }

    // Loads a background picture with the right import settings.
    private static Sprite LoadBackgroundSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Paints the floor tiles.
    private static void CreateTilemap(bool lab)
    {
        GameObject gridObject = new GameObject("Grid", typeof(Grid));
        gridObject.transform.SetParent(world, false);
        gridObject.GetComponent<Grid>().cellSize = Vector3.one;
        GameObject tileObject = new GameObject("Tilemap", typeof(Tilemap), typeof(TilemapRenderer));
        tileObject.transform.SetParent(gridObject.transform, false);
        tileObject.layer = LayerMask.NameToLayer("Ground");
        Tilemap tilemap = tileObject.GetComponent<Tilemap>();
        TilemapRenderer renderer = tileObject.GetComponent<TilemapRenderer>();
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 0;

        if (lab)
        {
            Tile[] top = { EnsureProvidedTile("Lab Floor 1"), EnsureProvidedTile("Lab Floor 2"),
                EnsureProvidedTile("Lab Floor 3"), EnsureProvidedTile("Lab Floor 4") };
            for (int x = -1; x <= 35; x++)
            {
                if (x == 4 || x == 5) continue;
                Tile topTile = top[Mathf.Abs(x) % top.Length];
                if (topTile) tilemap.SetTile(new Vector3Int(x, -1, 0), topTile);
            }
        }
        else
        {
            Tile left = LoadTile("Curb Left");
            Tile pavingA = LoadTile("Paving A");
            Tile pavingB = LoadTile("Paving B");
            Tile right = LoadTile("Curb Right");
            for (int x = -1; x <= 49; x++)
            {
                if (x == 20 || x == 21) continue;
                Tile tile = x == -1 ? left : x == 49 ? right : (x % 2 == 0 ? pavingA : pavingB);
                Tile mid = x % 2 == 0 ? pavingB : pavingA;
                if (tile) tilemap.SetTile(new Vector3Int(x, -1, 0), tile);
                if (mid) tilemap.SetTile(new Vector3Int(x, -2, 0), mid);
            }
        }
    }

    // Creates invisible walls at both ends.
    private static void CreateBoundaryWalls(float leftX, float rightX)
    {
        CreateBoundary("Left Boundary", leftX);
        CreateBoundary("Right Boundary", rightX);
    }

    // Creates one invisible wall.
    private static void CreateBoundary(string name, float x)
    {
        GameObject wall = CreateChild(name, world);
        wall.layer = LayerMask.NameToLayer("Ground");
        wall.transform.position = new Vector3(x, 2f, 0f);
        BoxCollider2D box = wall.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.5f, 9f);
    }

    // Creates an invisible floor between two points.
    private static void CreateGround(string name, float minX, float maxX)
    {
        GameObject obj = CreateChild(name, world);
        obj.layer = LayerMask.NameToLayer("Ground");
        obj.transform.position = new Vector3((minX + maxX) * 0.5f, -0.5f, 0f);
        BoxCollider2D collider = obj.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(maxX - minX, 1f);
    }

    // Creates a prop picture standing on the floor (optionally with a hitbox).
    private static GameObject CreateProp(string name, string path, Transform parent, float x, float bottomY,
        float scale, int order, bool collider, bool groundLayer)
    {
        Sprite sprite = LoadSprite(path);
        if (!sprite) return null;
        GameObject obj = CreateChild(name, parent);
        float gap = VisibleBottomGap(sprite);
        obj.transform.position = new Vector3(x,
            bottomY - (sprite.bounds.min.y + gap) * scale, 0f);
        obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = order;
        if (collider)
        {
            BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
            box.size = sprite.bounds.size;
            box.offset = sprite.bounds.center;
            if (groundLayer) obj.layer = LayerMask.NameToLayer("Ground");
        }
        return obj;
    }

    // Adds a hitbox to the bottom of a prop.
    private static void AddBaseCollider(GameObject obj, float width, float height)
    {
        if (!obj) return;
        obj.layer = LayerMask.NameToLayer("Ground");
        BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width / obj.transform.localScale.x, height / obj.transform.localScale.y);
        box.offset = new Vector2(0f, height * 0.5f / obj.transform.localScale.y);
    }

    // Creates the suit case.
    private static GameObject CreateSuitPod(float x)
    {
        GameObject pod = CreateProp("Suit Display", "Assets/Environment/Props/Level 01/Suit Pod Closed.png",
            gameplay, x, GroundY, 1f, 8, false, false);
        if (pod)
        {
            CreatePrompt("Suit Prompt", pod.transform, new Vector3(0f, 2.3f, 0f));
        }
        return pod;
    }

    // Creates the training dummy.
    private static GameObject CreateDummy(float x)
    {
        GameObject dummy = CreateProp("Training Dummy", "Assets/Environment/Props/Level 01/Training Dummy.png",
            gameplay, x, GroundY, 1.2f, 20, true, false);
        if (!dummy) return null;
        EnemyHealth health = dummy.AddComponent<EnemyHealth>();
        health.maxHealth = 1;
        health.ConfigureHealth(1);
        TrainingDummy training = dummy.AddComponent<TrainingDummy>();
        training.health = health;
        training.spriteRenderer = dummy.GetComponent<SpriteRenderer>();
        training.body = dummy.GetComponent<Collider2D>();
        training.brokenSprite = EnsureSpriteImport(
            "Assets/Environment/Props/Level 01/Training Dummy Broken.png", 64f, true);
        return dummy;
    }

    // Creates a lab character (Dr. Bayram, Shafiqa).
    private static GameObject CreateLabNpc(string name, string path, float x, int order, bool facePlayer)
    {
        float npcScale = name == "Shafiqa" ? 1.15f : 1f;
        GameObject npc = CreateProp(name, path, gameplay, x, GroundY, npcScale, order, false, false);
        if (npc && facePlayer)
        {
            FacePlayer face = npc.AddComponent<FacePlayer>();
            face.spriteFacesRight = true;
        }
        return npc;
    }

    // Creates a "Press E" prompt above something.
    private static GameObject CreatePrompt(string name, Transform parent, Vector3 localPosition)
    {
        if (!parent) return null;
        Sprite sprite = LoadSprite("Assets/UI/Sprites/Level 01/Interact E.png");
        if (!sprite) return null;
        GameObject obj = CreateChild(name, parent);
        obj.transform.localPosition = localPosition;
        obj.transform.localScale = Vector3.one * 0.65f;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 38;
        obj.SetActive(false);
        return obj;
    }

    // Creates a sign picture.
    private static void CreateSign(string name, string path, Transform parent, float x, float y, float scale, int order)
    {
        CreateSign(name, path, parent, new Vector3(x, y, 0f), scale, order, false);
    }

    private static void CreateSign(string name, string path, Transform parent, Vector3 position, float scale, int order, bool local)
    {
        Sprite sprite = LoadSprite(path);
        if (!sprite || !parent) return;
        GameObject obj = CreateChild(name, parent);
        if (local) obj.transform.localPosition = position;
        else obj.transform.position = position;
        obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = order;
    }

    // Creates a checkpoint.
    private static GameObject CreateCheckpoint(string name, float x)
    {
        GameObject beacon = CreateProp(name, "Assets/Environment/Props/Level 01/Checkpoint Beacon.png",
            gameplay, x, GroundY, 1f, 12, false, false);
        if (!beacon) return null;
        CircleCollider2D trigger = beacon.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 1.0f;
        trigger.offset = new Vector2(0f, 0.55f);
        Checkpoint checkpoint = beacon.AddComponent<Checkpoint>();
        SetPrivateVector2(checkpoint, "spawnOffset", new Vector2(0f, 0.1f));
        beacon.AddComponent<CheckpointEffect>();
        return beacon;
    }

    // Creates a gate with closed and open pictures.
    private static Gate CreateGate(string name, float x, float scale, string closedPath, string openPath)
    {
        Sprite closed = LoadSprite(closedPath);
        Sprite open = LoadSprite(openPath);
        if (!closed) return null;
        GameObject obj = CreateChild(name, world);
        obj.layer = LayerMask.NameToLayer("Ground");
        obj.transform.position = new Vector3(x, GroundY - closed.bounds.min.y * scale, 0f);
        obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = closed;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 10;
        BoxCollider2D blocker = obj.AddComponent<BoxCollider2D>();
        blocker.size = new Vector2(2.5f / scale, 2.8f / scale);
        blocker.offset = new Vector2(0f, 1.4f / scale);
        Gate gate = obj.AddComponent<Gate>();
        gate.ConfigureOpening(closed, open);
        gate.openingDuration = 0.6f;
        return gate;
    }

    // Removes unused fade screens.
    private static void PruneTransitionCanvases(Transform root)
    {
        List<Transform> transitions = new List<Transform>();
        foreach (Transform child in root)
            if (child.name.StartsWith("TransitionCanvas")) transitions.Add(child);
        for (int i = 1; i < transitions.Count; i++)
            Object.DestroyImmediate(transitions[i].gameObject);
        if (transitions.Count > 0 && !transitions[0].GetComponent<CanvasGroup>())
            transitions[0].gameObject.AddComponent<CanvasGroup>();
    }

    // Hides a child object by name, searching deeply.
    private static void HideDeep(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        if (found) found.gameObject.SetActive(false);
    }

    // Finds a child object by name, searching deeply.
    private static Transform FindDeep(Transform root, string name)
    {
        if (!root) return null;
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
    }

    // Finds a text element by name.
    private static TMP_Text FindText(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        return found ? found.GetComponent<TMP_Text>() : null;
    }

    private static readonly Dictionary<string, float> SpriteBottomGaps = new Dictionary<string, float>
    {
        { "Blue Thug Idle", 9f },
        { "e1-street-thug-idle_00", 9f },
        { "Crate Crusher Idle", 5f },
        { "dr-bayram-idle", 4f },
        { "shafiqa-idle", 4f },
        { "Jujube Market Stall", 4f },
        { "Cafe Stall", 7f },
        { "Jujube Formula Bench", 8f },
        { "Jujube Formula Board", 12f },
        { "Jujube Formula Cabinet", 1f },
        { "Jujube Coil Machine", 14f },
        { "Jujube Serum Vat", 1f },
        { "Crusher Cart", 18f },
        { "Basket", 3f },
        { "Locking Pin", 1f },
        { "Lever Up", 3f },
        { "Lever Down", 3f },
        { "Scorpion Parcel", 1f },
        { "Souk Gate Closed", 1f },
        { "Souk Gate Open", 1f },
        { "Boss Bar Fill", 1f }
    };

    // How many see-through rows are at the bottom of a picture (used to stand things on the floor).
    private static float VisibleBottomGap(Sprite sprite)
    {
        if (!sprite) return 0f;
        return SpriteBottomGaps.TryGetValue(sprite.name, out float gap)
            ? gap / Mathf.Max(1f, sprite.pixelsPerUnit)
            : 0f;
    }

    // Makes sure a tile picture is imported correctly.
    private static Sprite EnsureTileSprite(string name, string folder)
    {
        string path = folder + "/" + name + ".png";
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer)
        {
            bool dirty = importer.textureType != TextureImporterType.Sprite ||
                         importer.spriteImportMode != SpriteImportMode.Single ||
                         !Mathf.Approximately(importer.spritePixelsPerUnit, 64f) ||
                         importer.filterMode != FilterMode.Point ||
                         importer.textureCompression != TextureImporterCompression.Uncompressed;
            if (dirty)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Makes sure a picture is imported with the right size and pivot.
    private static Sprite EnsureSpriteImport(string path, float pixelsPerUnit, bool bottomPivot)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer)
        {
            bool dirty = importer.textureType != TextureImporterType.Sprite ||
                         importer.spriteImportMode != SpriteImportMode.Single ||
                         !Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit) ||
                         importer.filterMode != FilterMode.Point ||
                         importer.textureCompression != TextureImporterCompression.Uncompressed;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            if (bottomPivot)
            {
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.spriteAlignment != (int)SpriteAlignment.BottomCenter ||
                    settings.spritePivot != new Vector2(0.5f, 0f))
                {
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spritePivot = new Vector2(0.5f, 0f);
                    importer.SetTextureSettings(settings);
                    dirty = true;
                }
            }
            if (dirty) importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Makes sure a floor tile exists.
    private static Tile EnsureProvidedTile(string name)
    {
        const string folder = "Assets/Environment/Tilesets/Level 1 Provided";
        Sprite sprite = EnsureTileSprite(name, folder);
        if (!sprite) return null;
        string tilePath = folder + "/" + name + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (!tile)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, tilePath);
        }
        else if (tile.sprite != sprite)
        {
            tile.sprite = sprite;
            EditorUtility.SetDirty(tile);
        }
        return tile;
    }

    // Loads a picture (optionally one slice of a sheet by name).
    private static Sprite LoadSprite(string path, string namePart = null)
    {
        Sprite single = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (single && string.IsNullOrEmpty(namePart)) return single;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite && (string.IsNullOrEmpty(namePart) || sprite.name.Contains(namePart)))
                return sprite;
        }
        Debug.LogError("[Level1Mockup] Missing sprite: " + path);
        return null;
    }

    // Loads all slices of a picture sheet.
    private static Sprite[] LoadSprites(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .Where(s => s)
            .OrderBy(s => s.rect.x)
            .ThenBy(s => s.name, System.StringComparer.Ordinal)
            .ToArray();
    }

    // Re-slices the lab button sheet into its frames.
    public static Sprite[] RebuildButtonSheet()
    {
        return RebuildButtonSheet(
            "Assets/Environment/Props/Level 01/einab_lab_button_animation_spritesheet_transparent.png");
    }

    public static Sprite[] RebuildButtonSheet(string path)
    {
        return EnsureGridSheet(path, 3, 2, 320f, 0f);
    }

    // Re-slices the lab door sheet into its frames.
    public static Sprite[] RebuildDoorSheet(string path)
    {
        return EnsureSpriteSheet(path, 6, 226f, 0f);
    }

    // Slices a picture sheet into a grid of frames.
    private static Sprite[] EnsureGridSheet(string path, int columns, int rows,
        float pixelsPerUnit, float pivotY)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) return new Sprite[0];
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        int width = texture ? texture.width : 512 * columns;
        int height = texture ? texture.height : 512 * rows;
        int cellWidth = Mathf.Max(1, width / Mathf.Max(1, columns));
        int cellHeight = Mathf.Max(1, height / Mathf.Max(1, rows));
        List<SpriteMetaData> metas = new List<SpriteMetaData>();
        int index = 0;
        for (int row = rows - 1; row >= 0; row--)
        {
            for (int column = 0; column < columns; column++)
            {
                metas.Add(new SpriteMetaData
                {
                    name = Path.GetFileNameWithoutExtension(path) + "_" + index.ToString("00"),
                    rect = new Rect(column * cellWidth, row * cellHeight, cellWidth, cellHeight),
                    alignment = (int)SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, pivotY / cellHeight)
                });
                index++;
            }
        }
        importer.spritesheet = metas.ToArray();
        importer.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(s => s.name, System.StringComparer.Ordinal).ToArray();
    }

    // Loads a floor tile.
    private static Tile LoadTile(string name)
    {
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(
            "Assets/Environment/Tilesets/Level 1 Lab and Street/Tiles/" + name + ".asset");
        if (!tile) Debug.LogError("[Level1Mockup] Missing tile: " + name);
        return tile;
    }

    // Slices a picture sheet into a single row of frames.
    private static Sprite[] EnsureSpriteSheet(string path, int columns,
        float pixelsPerUnit = 70f, float pivotY = 4f)
    {
        Sprite[] existing = LoadSprites(path);
        if (existing.Length >= columns) return existing.Take(columns).ToArray();

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (!importer) return new Sprite[0];
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = pixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        int width = texture ? texture.width : 128 * columns;
        int height = texture ? texture.height : 128;
        int cellWidth = Mathf.Max(1, width / Mathf.Max(1, columns));
        List<SpriteMetaData> metas = new List<SpriteMetaData>();
        for (int i = 0; i < columns; i++)
        {
            metas.Add(new SpriteMetaData
            {
                name = Path.GetFileNameWithoutExtension(path) + "_" + i.ToString("00"),
                rect = new Rect(i * cellWidth, 0f, cellWidth, height),
                alignment = (int)SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, pivotY / height)
            });
        }
        importer.spritesheet = metas.ToArray();
        importer.SaveAndReimport();

        Sprite[] sprites = LoadSprites(path).Take(columns).ToArray();
        if (sprites.Length != columns)
            Debug.LogError($"[Level1Mockup] {path} sliced {sprites.Length}/{columns} sprites.");
        if (sprites.Any(s => !s))
            Debug.LogError($"[Level1Mockup] {path} contains a missing sprite.");
        return sprites;
    }

    // Loads a sound file.
    private static AudioClip LoadAudio(string path)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    // Creates a project folder if it does not exist.
    private static void EnsureFolder(string path)
    {
        if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // Menu item: opens the Level 1 scene.
    [MenuItem("Tools/Einab/Open Level 1")]
    public static void OpenLab()
    {
        EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
    }

    // Menu item: fixes the import settings of new Level 1 pictures.
    [MenuItem("Tools/Einab/Fix Level 1 New Sprite Imports")]
    public static void FixNewSpriteImports()
    {
        EnsureSpriteImport("Assets/Environment/Props/Level 01/Training Dummy Broken.png", 64f, true);
        EnsureSpriteImport("Assets/Environment/Props/Level 01/Lab Pit.png", 64f, false);
        EnsureSpriteImport("Assets/Environment/Props/Level 01/Market Pit.png", 64f, false);
        AssetDatabase.SaveAssets();
        Debug.Log("[Level1Mockup] New sprite import settings applied.");
    }

    // Menu item: applies a list of fixes to the lab scene (floors, character heights, props).
    [MenuItem("Tools/Einab/Apply Lab Scene Fixes")]
    public static void ApplyLabSceneFixes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Level1Mockup] Exit Play Mode first.");
            return;
        }

        Scene scene = EditorSceneManager.GetActiveScene();
        if (scene.path != LabScenePath)
        {
            Debug.LogWarning("[Level1Mockup] Open Level01 before applying the lab fixes.");
            return;
        }

        CameraFollow follow = Object.FindObjectOfType<CameraFollow>();
        Camera camera = Camera.main;
        if (!camera && follow) camera = follow.GetComponent<Camera>();
        if (camera)
        {
            camera.orthographicSize = 3.8f;
            float halfWidth = camera.orthographicSize * camera.aspect;
            const float labWidth = 35.75f;
            float middle = labWidth * 0.5f;
            float minX = Mathf.Min(halfWidth, middle);
            float maxX = Mathf.Max(labWidth - halfWidth, middle);
            if (follow)
            {
                follow.SetBounds(new Vector2(minX, 2.85f), new Vector2(maxX, 2.85f));
                follow.SnapToTarget();
                EditorUtility.SetDirty(follow);
            }
            EditorUtility.SetDirty(camera);
        }

        GameObject oldWall = GameObject.Find("Lab Exit Wall");
        if (oldWall) Object.DestroyImmediate(oldWall);

        Sprite[] doorFrames = EnsureSpriteSheet(
            "Assets/Environment/Props/Level 01/Pixel-Art Teal Door Aligned.png", 6, 226f, 0f);
        Sprite[] buttonFrames = new Sprite[0];

        GameObject shutter = GameObject.Find("Lab Sliding Shutter");
        Gate doorGate = null;
        if (!shutter)
        {
            shutter = new GameObject("Lab Sliding Shutter");
            shutter.transform.position = new Vector3(34.32f, 0f, 0f);
        }
        SpriteRenderer doorRenderer = shutter.GetComponent<SpriteRenderer>();
        bool newDoorRenderer = !doorRenderer;
        if (!doorRenderer) doorRenderer = shutter.AddComponent<SpriteRenderer>();
        if (newDoorRenderer && doorFrames.Length > 0) doorRenderer.sprite = doorFrames[0];
        if (newDoorRenderer)
        {
            doorRenderer.sortingLayerName = "Ground";
            doorRenderer.sortingOrder = 10;
        }
        EditorUtility.SetDirty(doorRenderer);

        BoxCollider2D doorBlocker = shutter.GetComponent<BoxCollider2D>();
        bool newDoorBlocker = !doorBlocker;
        if (!doorBlocker) doorBlocker = shutter.AddComponent<BoxCollider2D>();
        if (newDoorBlocker && doorRenderer.sprite)
        {
            Vector2 doorSize = doorRenderer.sprite.bounds.size;
            doorBlocker.size = new Vector2(doorSize.x * 0.92f, doorSize.y);
            doorBlocker.offset = new Vector2(0f, doorSize.y * 0.5f + doorRenderer.sprite.bounds.min.y);
        }
        EditorUtility.SetDirty(doorBlocker);

        doorGate = shutter.GetComponent<Gate>();
        if (!doorGate) doorGate = shutter.AddComponent<Gate>();
        if (doorFrames.Length > 0) doorGate.ConfigureOpening(doorFrames, 1f);
        EditorUtility.SetDirty(doorGate);

        Transform oldPrompt = FindDeep(shutter.transform, "Lab Exit Prompt");
        GameObject doorPrompt = oldPrompt ? oldPrompt.gameObject : null;
        if (doorPrompt) doorPrompt.SetActive(false);

        GameObject button = GameObject.Find("Lab Door Button");
        Sprite interactSprite = LoadSprite("Assets/UI/Sprites/Level 01/Interact E.png");

        GameObject suit = GameObject.Find("Suit Display");
        bool newSuit = !suit;
        if (!suit) suit = new GameObject("Suit Display");
        if (newSuit)
        {
            Vector3 suitPosition = button ? button.transform.position : new Vector3(29.329f, 0f, 0f);
            suit.transform.position = new Vector3(suitPosition.x, suitPosition.y, 0f);
        }
        SpriteRenderer suitRenderer = suit.GetComponent<SpriteRenderer>();
        bool newSuitRenderer = !suitRenderer;
        if (!suitRenderer) suitRenderer = suit.AddComponent<SpriteRenderer>();
        Sprite suitClosed = LoadSprite("Assets/Environment/Props/Level 01/Suit Display.png");
        Sprite suitOpen = LoadSprite("Assets/Environment/Props/Level 01/Suit Display Open.png");
        if (newSuitRenderer && suitClosed) suitRenderer.sprite = suitClosed;
        if (newSuitRenderer)
        {
            suitRenderer.sortingLayerName = "Ground";
            suitRenderer.sortingOrder = 9;
        }
        EditorUtility.SetDirty(suitRenderer);

        Transform existingSuitPrompt = FindDeep(suit.transform, "Suit Prompt");
        bool newSuitPrompt = !existingSuitPrompt;
        GameObject suitPrompt = existingSuitPrompt ? existingSuitPrompt.gameObject : null;
        if (!suitPrompt)
        {
            suitPrompt = new GameObject("Suit Prompt");
            suitPrompt.transform.SetParent(suit.transform, false);
        }
        if (newSuitPrompt)
        {
            suitPrompt.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            suitPrompt.transform.localScale = Vector3.one * 0.65f;
        }
        SpriteRenderer suitPromptRenderer = suitPrompt.GetComponent<SpriteRenderer>();
        if (!suitPromptRenderer) suitPromptRenderer = suitPrompt.AddComponent<SpriteRenderer>();
        if (!suitPromptRenderer.sprite && interactSprite) suitPromptRenderer.sprite = interactSprite;
        if (newSuitPrompt)
        {
            suitPromptRenderer.sortingLayerName = "Ground";
            suitPromptRenderer.sortingOrder = 39;
        }
        suitPrompt.SetActive(false);
        EditorUtility.SetDirty(suitPrompt);

        SuitDisplay suitDisplay = LabPropAnimatorBuilder.BuildForScene(
            shutter, doorFrames, button, buttonFrames, suit, suitClosed, suitOpen);

        GameObject leftWall = GameObject.Find("Left Boundary");
        if (leftWall)
        {
            leftWall.transform.position = new Vector3(0.1f, 2f, 0f);
            EditorUtility.SetDirty(leftWall);
        }

        GameObject rightWall = GameObject.Find("Right Boundary");
        if (rightWall)
        {
            rightWall.transform.position = new Vector3(35.9f, 2f, 0f);
            EditorUtility.SetDirty(rightWall);
        }

        AlignSceneCharacter("Dr. Bayram", 4f);
        AlignSceneCharacter("Shafiqa", 4f);

        AnimationSet civilian = CreateCivilianAnimations();
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player)
        {
            BoxCollider2D box = player.GetComponent<BoxCollider2D>();
            if (box)
            {
                box.offset = new Vector2(box.offset.x, box.size.y * 0.5f);
                EditorUtility.SetDirty(box);
            }

            Animator playerAnimator = player.GetComponent<Animator>();
            if (playerAnimator)
            {
                playerAnimator.runtimeAnimatorController = civilian.controller;
                EditorUtility.SetDirty(playerAnimator);
            }

            SpriteRenderer playerSprite = player.GetComponent<SpriteRenderer>();
            if (playerSprite)
            {
                playerSprite.sprite = civilian.idle;
                EditorUtility.SetDirty(playerSprite);
            }
        }

        Level1LabManager labManager = Object.FindObjectOfType<Level1LabManager>();
        if (labManager)
        {
            labManager.civilianController = civilian.controller;
            labManager.civilianSprite = civilian.idle;
            labManager.exitButton = null;
            labManager.exitDoor = shutter ? shutter.transform : null;
            labManager.labGate = doorGate;
            labManager.exitPrompt = doorPrompt;
            labManager.suitPod = suit.transform;
            labManager.suitPodRenderer = suitRenderer;
            labManager.suitPodClosed = suitClosed;
            labManager.suitPodOpen = suitOpen;
            labManager.suitDisplay = suitDisplay;
            labManager.suitPrompt = suitPrompt;
            EditorUtility.SetDirty(labManager);
        }

        EinabHud hud = Object.FindObjectOfType<EinabHud>();
        if (hud)
        {
            hud.FixObjectiveLayout();
            EditorUtility.SetDirty(hud);
        }

        GameObject hintCanvas = GameObject.Find("HintCanvas");
        if (hintCanvas) hintCanvas.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Level1Mockup] Lab scene fixes applied. Background objects were not touched.");
    }

    // Stretches a floor piece between two points.
    private static void ApplyGroundSpan(string name, float minX, float maxX)
    {
        GameObject ground = GameObject.Find(name);
        if (!ground) return;
        ground.transform.position = new Vector3((minX + maxX) * 0.5f, -0.5f, 0f);
        BoxCollider2D box = ground.GetComponent<BoxCollider2D>();
        if (box)
        {
            box.size = new Vector2(maxX - minX, 1f);
            box.offset = Vector2.zero;
        }
        EditorUtility.SetDirty(ground);
    }

    // Moves a character so their feet touch the floor.
    private static void AlignSceneCharacter(string name, float gapPixels)
    {
        GameObject obj = GameObject.Find(name);
        if (!obj) return;
        SpriteRenderer renderer = obj.GetComponent<SpriteRenderer>();
        if (renderer && renderer.sprite)
        {
            float scaleY = Mathf.Abs(obj.transform.lossyScale.y);
            obj.transform.position = new Vector3(obj.transform.position.x,
                -(renderer.sprite.bounds.min.y +
                    gapPixels / renderer.sprite.pixelsPerUnit) * scaleY, 0f);
            EditorUtility.SetDirty(obj);
        }

        FacePlayer face = obj.GetComponent<FacePlayer>();
        if (!face) face = obj.AddComponent<FacePlayer>();
        face.spriteRenderer = renderer;
        face.spriteFacesRight = true;
        EditorUtility.SetDirty(face);
    }

    // Menu item: checks that everything in Level 1 stands on the floor and prints a report.
    [MenuItem("Tools/Einab/Audit Level 1 Grounding")]
    public static void AuditGrounding()
    {
        Scene scene = EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        GameObject market = roots.FirstOrDefault(root => root.name == "Market Street");
        bool wasMarketActive = market && market.activeSelf;
        try
        {
            if (market) market.SetActive(true);
            AuditSceneGrounding(scene, roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>()));
        }
        finally
        {
            if (market) market.SetActive(wasMarketActive);
        }
    }

    // Checks every picture in a scene for floating or sunken objects.
    private static void AuditSceneGrounding(Scene scene, IEnumerable<SpriteRenderer> renderers)
    {
        Debug.Log("[GroundAudit] " + scene.name);
        int checkedCount = 0;
        int issues = 0;
        int elevated = 0;
        foreach (SpriteRenderer renderer in renderers)
        {
            if (!renderer || !renderer.gameObject.activeInHierarchy) continue;
            if (renderer.sortingOrder < 0) continue;
            if (renderer.GetComponentInParent<Canvas>()) continue;
            if (renderer.GetComponent<TilemapRenderer>()) continue;

            string name = renderer.gameObject.name;
            if (name.Contains("Prompt") || name.Contains("Sign") || name.Contains("Board") ||
                name.Contains("Warning") || name.Contains("Boss Bar") || name.Contains("Pit") ||
                name.Contains("Fill") || name.Contains("Cable Gap") || name.Contains("Pin") ||
                name.Contains("Lever") || name.Contains("Crusher Cart") || name.Contains("Crusher Crate") ||
                name.Contains("Cart Jujube") || name.Contains("Cart Jujubes") ||
                name.Contains("Attack Warning") || name.Contains("Suit Prompt"))
                continue;
            if (renderer.transform.parent && renderer.transform.parent.GetComponent<SpriteRenderer>())
                continue;

            Sprite sprite = renderer.sprite;
            if (!sprite) continue;

            float scaleY = Mathf.Abs(renderer.transform.lossyScale.y);
            float gap = VisibleBottomGap(sprite);
            float bottom = renderer.bounds.min.y + gap * scaleY;
            checkedCount++;

            if (name == "Player")
            {
                Collider2D collider = renderer.GetComponent<Collider2D>();
                float colliderBottom = collider ? collider.bounds.min.y : bottom;
                Debug.Log($"[GroundAudit] {name}: spriteRectBottom={bottom:F3} colliderBottom={colliderBottom:F3} pos={renderer.transform.position}");
                continue;
            }

            bool elevatedByDesign = name.Contains("Awning") || name.Contains("Arena Crates B");
            if (elevatedByDesign)
            {
                elevated++;
                Debug.Log($"[GroundAudit] {name}: elevated by design ({bottom:F3})");
            }
            else if (Mathf.Abs(bottom) > 0.08f)
            {
                issues++;
                Debug.LogWarning($"[GroundAudit] {name}: visibleBottom={bottom:F3} (y={renderer.transform.position.y:F3}, scaleY={scaleY:F2})");
            }
            else
            {
                Debug.Log($"[GroundAudit] {name}: grounded ({bottom:F3})");
            }
        }
        Debug.Log($"[GroundAudit] {scene.name}: checked={checkedCount} offGround={issues} elevatedByDesign={elevated}");
    }

    // Menu item: switches to the Game view.
    [MenuItem("Tools/Einab/Focus Game View")]
    public static void FocusGameView()
    {
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }

    // Menu item: opens Level 1 and presses Play.
    [MenuItem("Tools/Einab/Play Level 1")]
    public static void PlayLab()
    {
        EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
        FocusGameView();
        EditorApplication.isPlaying = true;
    }

    // Creates an empty child object.
    private static GameObject CreateChild(string name, Transform parent)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    // Creates an empty UI child object.
    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child;
    }

    // Sets a hidden (private) field on a component from the editor.
    private static void SetPrivateObject(Object target, string property, Object value)
    {
        if (!target) return;
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty prop = serialized.FindProperty(property);
        if (prop == null) return;
        prop.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPrivateFloat(Object target, string property, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty prop = serialized.FindProperty(property);
        if (prop == null) return;
        prop.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPrivateInt(Object target, string property, int value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty prop = serialized.FindProperty(property);
        if (prop == null) return;
        prop.intValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPrivateVector2(Object target, string property, Vector2 value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty prop = serialized.FindProperty(property);
        if (prop == null) return;
        prop.vector2Value = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
