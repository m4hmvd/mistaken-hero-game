#if UNITY_EDITOR
using EinabMan.Core;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Level01Builder
{
    private const string ScenePath = "Assets/Scenes/Level01.unity";
    private const string Level6Path = "Assets/Scenes/Level06.unity";
    private const string RootName = "Level01";
    private const float GroundY = -1.55f;

    private static Transform world;
    private static Transform gameplay;
    private static Transform systems;
    private static Transform uiRoot;

    [MenuItem("Tools/Einab/Rebuild Level 01")]
    public static void RebuildLevel01()
    {
        BuildLevel();
    }

    private static bool BuildLevel()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Level01Builder] Exit Play Mode before building Level 01.");
            return false;
        }

        try
        {
            Debug.Log("[Level01Builder] Build started.");
            EditorSceneManager.SaveOpenScenes();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            GameObject previous = GameObject.Find(RootName);
            if (previous) UnityEngine.Object.DestroyImmediate(previous);

            GameObject root = new GameObject(RootName);
            world = CreateChild("World", root.transform).transform;
            gameplay = CreateChild("Gameplay", root.transform).transform;
            systems = CreateChild("Systems", root.transform).transform;
            uiRoot = CreateChild("UI", root.transform).transform;

            CreateBackgrounds();
            CreateGroundColliders();
            CreateLab();
            CreateStreet();
            CreatePlayer(out GameObject playerObject, out PlayerController playerController,
                out PlayerAbilities playerAbilities, out PlayerHealth playerHealth, out Animator playerAnimator);
            CreateStreetThugs(out EnemyHealth thugOne, out EnemyHealth thugTwo);
            CreateCamera(playerObject);

            RuntimeAnimatorController asfourController = CreateAsfourController();
            RuntimeAnimatorController heroController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Characters/EinabMan/Animation/Idle/Idle_0.controller");
            RuntimeAnimatorController thugController = CreateStreetThugController();

            if (asfourController)
            {
                playerAnimator.runtimeAnimatorController = asfourController;
                Sprite asfourIdle = LoadSprite("Assets/Characters/Asfour/Sprites/Asfour_Idle.png", "Idle_0");
                SpriteRenderer playerRenderer = playerObject.GetComponent<SpriteRenderer>();
                if (playerRenderer && asfourIdle) playerRenderer.sprite = asfourIdle;
            }

            AssignThugController(thugOne, thugController);
            AssignThugController(thugTwo, thugController);

            EinabHud hud = CreateHud();
            GameObject dialogueCanvas = CreateDialogueUI(scene);
            DialogueManager dialogue = CreateDialogueManager(dialogueCanvas);
            TMP_FontAsset font = dialogue && dialogue.lineText ? dialogue.lineText.font : TMP_Settings.defaultFontAsset;

            CreateCompleteUI(font, out GameObject completePanel, out TMP_Text completeStats, out Button playAgainButton);
            CreatePauseUI(font, out GameObject pausePanel);
            CreateEventSystem();
            AudioManager audioManager = CreateAudioManager();

            GameObject dummy = CreateProp("Training Dummy", "Assets/Environment/Props/Level 01/Training Dummy.png",
                gameplay, 10.8f, GroundY, 1f, 12, true, false);
            EnemyHealth dummyHealth = dummy.AddComponent<EnemyHealth>();
            dummyHealth.maxHealth = 1;
            TrainingDummy dummyBreak = dummy.AddComponent<TrainingDummy>();
            dummyBreak.health = dummyHealth;

            GameObject suitCase = CreateProp("Prototype Suit Case", "Assets/Environment/Props/Level 01/Prototype Suit Case.png",
                gameplay, 14.4f, GroundY, 1f, 12, false, false);
            GameObject suitPrompt = CreatePrompt("Suit Prompt", suitCase.transform, new Vector3(0f, 1.35f, 0f));

            GameObject shutter = CreateProp("Lab Sliding Shutter", "Assets/Environment/Props/Level 01/Lab Sliding Shutter.png",
                gameplay, 17.1f, GroundY, 1f, 11, true, false);
            Gate labGate = shutter.AddComponent<Gate>();
            labGate.openHeight = 3f;
            labGate.openSpeed = 2f;

            GameObject checkpoint = CreateProp("Checkpoint Beacon", "Assets/Environment/Props/Level 01/Checkpoint Beacon.png",
                gameplay, 19.5f, GroundY, 1f, 12, false, false);
            CircleCollider2D checkpointTrigger = checkpoint.AddComponent<CircleCollider2D>();
            checkpointTrigger.isTrigger = true;
            checkpointTrigger.radius = 1.05f;
            checkpointTrigger.offset = new Vector2(0f, 0.55f);
            Checkpoint checkpointScript = checkpoint.AddComponent<Checkpoint>();
            SetPrivateVector2(checkpointScript, "spawnOffset", new Vector2(0f, 0.6f));

            GameObject shopkeeper = CreateProp("Shopkeeper", "Assets/Characters/Level 01/Shopkeeper/Shopkeeper.png",
                gameplay, 51.8f, GroundY, 1f, 12, false, false, "Idle 01");
            GameObject shopkeeperPrompt = CreatePrompt("Shopkeeper Prompt", shopkeeper.transform, new Vector3(0f, 1.9f, 0f));
            CreateProp("Produce Cart", "Assets/Environment/Props/Level 01/Produce Cart.png",
                gameplay, 52.9f, GroundY, 1f, 13, false, false);
            CreateProp("Shop Awning", "Assets/Environment/Props/Level 01/Market Awning Platform.png",
                gameplay, 52.2f, 1.25f, 1f, 13, false, false);

            GameObject exitArch = CreateProp("Market Exit Arch", "Assets/Environment/Props/Level 01/Market Exit Arch.png",
                gameplay, 55.6f, GroundY, 1f, 11, false, false);
            GameObject exitGateObject = CreateChild("Exit Gate Blocker", gameplay);
            exitGateObject.transform.localPosition = new Vector3(55.6f, GroundY + 1.3f, 0f);
            BoxCollider2D exitBlocker = exitGateObject.AddComponent<BoxCollider2D>();
            exitBlocker.size = new Vector2(1.4f, 2.6f);
            Gate exitGate = exitGateObject.AddComponent<Gate>();
            exitGate.openHeight = 0f;

            GameObject grape = CreateSprite("Optional Grape", "Assets/Items/Sprites/Level 02/Optional Grape.png",
                gameplay, new Vector3(33.6f, 1.95f, 0f), 1f, 15);
            CircleCollider2D grapeTrigger = grape.AddComponent<CircleCollider2D>();
            grapeTrigger.isTrigger = true;
            grapeTrigger.radius = 0.55f;
            grape.AddComponent<GrapePickup>();

            GameObject pit = CreateChild("Pit", gameplay);
            pit.transform.localPosition = new Vector3(33.75f, -2.05f, 0f);
            pit.transform.localScale = new Vector3(2.5f, 1.0f, 1f);
            SpriteRenderer pitRenderer = pit.AddComponent<SpriteRenderer>();
            pitRenderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            pitRenderer.color = new Color(0.04f, 0.03f, 0.07f, 1f);
            pitRenderer.sortingLayerName = "Default";
            pitRenderer.sortingOrder = 5;

            GameObject deadlyDrop = CreateChild("Deadly Drop", gameplay);
            deadlyDrop.transform.localPosition = new Vector3(33.75f, -4f, 0f);
            BoxCollider2D dropTrigger = deadlyDrop.AddComponent<BoxCollider2D>();
            dropTrigger.isTrigger = true;
            dropTrigger.size = new Vector2(2.6f, 2f);
            deadlyDrop.AddComponent<DeadlyDrop>();

            CreateNpc("Dr. Bayram", "Assets/Characters/DrBayram/Animations/idle/dr-bayram-idle.png", 4.2f, 12);
            CreateNpc("Shafiqa", "Assets/Characters/Shafiqa/Animations/idle/shafiqa-idle.png", 3.0f, 12);

            GameObject managerObject = CreateChild("Level1Manager", systems);
            Level1Manager manager = managerObject.AddComponent<Level1Manager>();
            manager.player = playerObject.transform;
            manager.controller = playerController;
            manager.health = playerHealth;
            manager.abilities = playerAbilities;
            manager.playerAnimator = playerAnimator;
            manager.civilianController = asfourController;
            manager.heroController = heroController;
            manager.hud = hud;
            manager.dialogue = dialogue;
            manager.completePanel = completePanel;
            manager.completeStats = completeStats;
            manager.playAgainButton = playAgainButton;
            manager.pausePanel = pausePanel;
            manager.trainingDeck = GameObject.Find("Training Deck")?.transform;
            manager.deckTop = GroundY + 49f / 64f;
            manager.deckLeft = 7.5f - 128f / 64f;
            manager.deckRight = 7.5f + 128f / 64f;
            manager.dummy = dummyHealth;
            manager.suitCase = suitCase.transform;
            manager.suitPrompt = suitPrompt;
            manager.labGate = labGate;
            manager.checkpoint = checkpoint.transform;
            manager.shopkeeper = shopkeeper.transform;
            manager.shopkeeperPrompt = shopkeeperPrompt;
            manager.thugs = new[] { thugOne, thugTwo };
            manager.exitGate = exitGate;
            manager.exitArchRenderer = exitArch.GetComponent<SpriteRenderer>();
            manager.exitX = 55.6f;
            manager.audioManager = audioManager;
            manager.jumpClip = LoadAudio("Assets/Audio/SFX/Level 01/High Jump.wav");
            manager.punchClip = LoadAudio("Assets/Audio/SFX/Level 01/Basic Punch.wav");
            manager.hitClip = LoadAudio("Assets/Audio/SFX/Level 01/Hit.wav");
            manager.checkpointClip = LoadAudio("Assets/Audio/SFX/Level 01/Checkpoint.wav");
            manager.pickupClip = LoadAudio("Assets/Audio/SFX/Level 07/Grape Pickup.wav");
            manager.suitClip = LoadAudio("Assets/Audio/SFX/Level 01/Grape Formula Flash.wav");
            manager.hurtClip = LoadAudio("Assets/Audio/SFX/Level 01/Hit.wav");
            manager.knockoutClip = LoadAudio("Assets/Audio/SFX/Level 01/Knockout.wav");
            manager.victoryClip = LoadAudio("Assets/Audio/SFX/Level 07/Victory.wav");

            EnsureBuildSettings();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = root;

            Debug.Log("[Level01Builder] Build complete. Level 01 is ready in Assets/Scenes/Level01.unity.");
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[Level01Builder] Build failed: " + exception);
            return false;
        }
    }

    private static void CreateBackgrounds()
    {
        CreateSprite("Lab Background", "Assets/Environment/Backgrounds/Level 01/Bayram Lab - Simple Background.png",
            world, new Vector3(8.875f, 2.50f, 0f), 1.28f, 0);

        CreateSprite("Street Background", "Assets/Environment/Backgrounds/Level 01/Cairo Market Route.png",
            world, new Vector3(36.9f, 2.40f, 0f), 2.09f, 0);
    }

    private static void CreateGroundColliders()
    {
        CreateGround("Lab Ground", 0f, 18.2f);
        CreateGround("Street Ground Left", 18.2f, 32.5f);
        CreateGround("Street Ground Right", 35f, 57.5f);
    }

    private static void CreateGround(string name, float minX, float maxX)
    {
        GameObject ground = CreateChild(name, world);
        ground.layer = LayerMask.NameToLayer("Ground");
        ground.transform.localPosition = new Vector3((minX + maxX) * 0.5f, GroundY - 0.5f, 0f);
        BoxCollider2D collider = ground.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(maxX - minX, 1f);
    }

    private static void CreateLab()
    {
        CreateProp("Grape Serum Vat", "Assets/Environment/Props/Level 01/Grape Serum Vat.png",
            world, 0.7f, GroundY, 1f, 9, false, false);
        CreateProp("Formula Chalkboard", "Assets/Environment/Props/Level 01/Formula Chalkboard.png",
            world, 2.2f, 0.3f, 1f, 9, false, false);
        CreateProp("Formula Bench", "Assets/Environment/Props/Level 01/Formula Bench.png",
            world, 4.8f, GroundY, 1f, 9, false, false);
        CreateProp("Copper Coil Machine", "Assets/Environment/Props/Level 01/Copper Coil Machine.png",
            world, 12.6f, GroundY, 1f, 9, false, false);
        CreateProp("Formula Cabinet", "Assets/Environment/Props/Level 01/Formula Cabinet.png",
            world, 15.8f, GroundY, 1f, 9, false, false);

        GameObject deck = CreateProp("Training Deck", "Assets/Environment/Props/Level 01/Training Deck.png",
            gameplay, 7.5f, GroundY, 1f, 10, true, true);
        deck.name = "Training Deck";
    }

    private static void CreateStreet()
    {
        CreateProp("Market Crate 1", "Assets/Environment/Props/Level 01/Market Crate.png",
            world, 25.2f, GroundY, 1f, 10, true, true);
        CreateProp("Market Crate 2", "Assets/Environment/Props/Level 01/Market Crate.png",
            world, 25.2f, GroundY + 54f / 64f, 1f, 10, true, true);
        CreateProp("Market Awning Platform", "Assets/Environment/Props/Level 01/Market Awning Platform.png",
            world, 28.2f, GroundY + 1.8f - 52f / 64f, 1f, 10, true, true);
        CreateProp("Carved Balcony Platform", "Assets/Environment/Props/Level 01/Carved Balcony Platform.png",
            world, 31.2f, GroundY + 2.8f - 44f / 64f, 1f, 10, true, true);
    }

    private static void CreateNpc(string name, string spritePath, float x, int order)
    {
        Sprite sprite = LoadSprite(spritePath);
        if (!sprite) return;

        GameObject npc = CreateSprite(name, sprite, gameplay,
            new Vector3(x, GroundY - sprite.bounds.min.y, 0f), 1f, order);
        if (npc) npc.name = name;
    }

    private static void CreatePlayer(out GameObject playerObject, out PlayerController controller,
        out PlayerAbilities abilities, out PlayerHealth health, out Animator animator)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EinabMan.prefab");
        playerObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gameplay);
        playerObject.name = "Player";
        playerObject.tag = "Player";
        playerObject.transform.localPosition = new Vector3(2.2f, GroundY, 0f);
        playerObject.transform.localScale = Vector3.one;

        controller = playerObject.AddComponent<PlayerController>();
        controller.moveSpeed = 5f;
        controller.jumpHeight = 8f;
        controller.Spacebar = KeyCode.Space;
        controller.L = KeyCode.A;
        controller.R = KeyCode.D;
        controller.groundCheck = playerObject.transform.Find("groundCheck");
        controller.groundCheckRadius = 0.2f;
        controller.whatIsGround = LayerMask.GetMask("Ground");

        abilities = playerObject.AddComponent<PlayerAbilities>();
        abilities.punchDamage = 1;
        abilities.punchCooldown = 0.4f;
        abilities.superPunchDamage = 3;
        abilities.superPunchCooldown = 3f;
        abilities.attackOffset = new Vector2(0.8f, 0f);
        abilities.attackRadius = 0.6f;
        abilities.hitDelay = 0.1f;
        abilities.dashSpeed = 14f;
        abilities.dashDuration = 0.18f;
        abilities.dashCooldown = 0.8f;
        abilities.allowSuperPunch = false;
        abilities.allowAirDash = false;
        abilities.playerMovementScript = "PlayerController";

        health = playerObject.GetComponent<PlayerHealth>();
        animator = playerObject.GetComponent<Animator>();

        Rigidbody2D body = playerObject.GetComponent<Rigidbody2D>();
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.gravityScale = 2f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        SpriteRenderer renderer = playerObject.GetComponent<SpriteRenderer>();
        renderer.sortingLayerName = "Player";
        renderer.sortingOrder = 0;
    }

    private static void CreateStreetThugs(out EnemyHealth thugOne, out EnemyHealth thugTwo)
    {
        thugOne = CreateThug("Street Thug 1", 43.4f);
        thugTwo = CreateThug("Street Thug 2", 47.8f);
    }

    private static EnemyHealth CreateThug(string name, float x)
    {
        Sprite idle = LoadSprite("Assets/Characters/StreetThug/Animations/idle/e1-street-thug-idle.png");
        GameObject thug = CreateSprite(name, idle, gameplay,
            new Vector3(x, GroundY - idle.bounds.min.y, 0f), 1f, 15);
        thug.name = name;

        Animator animator = thug.AddComponent<Animator>();
        animator.applyRootMotion = false;

        Rigidbody2D body = thug.AddComponent<Rigidbody2D>();
        body.gravityScale = 1f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D collider = thug.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.8f, 1.5f);
        collider.offset = new Vector2(0f, 0.75f);

        EnemyHealth health = thug.AddComponent<EnemyHealth>();
        health.maxHealth = 2;

        GuardLogic guard = thug.AddComponent<GuardLogic>();
        guard.moveSpeed = 1.5f;
        guard.chaseRange = 6f;
        guard.attackRange = 1.2f;
        guard.attackCooldown = 1.5f;
        guard.strikeDuration = 0.8f;
        guard.isActive = true;
        guard.spriteFacesRight = true;
        guard.leftLimit = CreateLimit(name + " Left Limit", x - 4f);
        guard.rightLimit = CreateLimit(name + " Right Limit", x + 4f);

        return health;
    }

    private static Transform CreateLimit(string name, float x)
    {
        GameObject limit = CreateChild(name, gameplay);
        limit.transform.localPosition = new Vector3(x, GroundY, 0f);
        return limit.transform;
    }

    private static void AssignThugController(EnemyHealth thug, RuntimeAnimatorController controller)
    {
        if (!thug || !controller) return;
        Animator animator = thug.GetComponent<Animator>();
        if (animator) animator.runtimeAnimatorController = controller;
    }

    private static void CreateCamera(GameObject player)
    {
        GameObject cameraObject = CreateChild("Main Camera", systems);
        cameraObject.tag = "MainCamera";
        cameraObject.transform.localPosition = new Vector3(8.9f, 2.45f, -10f);

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.55f, 0.78f, 0.95f);
        cameraObject.AddComponent<AudioListener>();

        CameraFollow follow = cameraObject.AddComponent<CameraFollow>();
        SetPrivate(follow, "target", player.transform);
        SetPrivateFloat(follow, "cameraSpeed", 5f);
        SetPrivateFloat(follow, "minX", 8.9f);
        SetPrivateFloat(follow, "maxX", 48f);
        SetPrivateFloat(follow, "minY", 2.45f);
        SetPrivateFloat(follow, "maxY", 2.45f);
    }

    private static EinabHud CreateHud()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Prefabs/Einab HUD.prefab");
        GameObject hudObject = (GameObject)PrefabUtility.InstantiatePrefab(prefab, uiRoot);
        hudObject.name = "Einab HUD";

        Canvas canvas = hudObject.GetComponent<Canvas>();
        if (canvas) canvas.sortingOrder = 10;

        EinabHud hud = hudObject.GetComponent<EinabHud>();
        SetPrivateEnum(hud, "startingStage", 0);
        return hud;
    }

    private static GameObject CreateDialogueUI(Scene scene)
    {
        Scene level6 = SceneManager.GetSceneByPath(Level6Path);
        bool opened = !level6.IsValid();
        if (opened) level6 = EditorSceneManager.OpenScene(Level6Path, OpenSceneMode.Additive);

        GameObject source = null;
        foreach (GameObject rootObject in level6.GetRootGameObjects())
        {
            if (rootObject.name == "DialogueCanvas")
            {
                source = rootObject;
                break;
            }
        }

        GameObject clone = null;
        if (source)
        {
            clone = UnityEngine.Object.Instantiate(source);
            clone.name = "DialogueCanvas";
            SceneManager.MoveGameObjectToScene(clone, scene);
            clone.transform.SetParent(uiRoot, false);
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localScale = Vector3.one;

            Canvas canvas = clone.GetComponent<Canvas>();
            if (canvas) canvas.sortingOrder = 20;

            Transform box = FindDeep(clone.transform, "DialogueBox");
            if (box) box.gameObject.SetActive(false);
        }

        if (opened) EditorSceneManager.CloseScene(level6, true);

        if (clone) return clone;

        Debug.LogWarning("[Level01Builder] Level 06 DialogueCanvas was not found. Building a fallback dialogue box.");
        return CreateFallbackDialogueUI();
    }

    private static GameObject CreateFallbackDialogueUI()
    {
        GameObject canvasObject = CreateCanvas("DialogueCanvas", 20);
        GameObject panel = CreatePanel(canvasObject.transform, "DialogueBox", new Color(0.05f, 0.06f, 0.12f, 0.96f));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.08f, 0.05f);
        rect.anchorMax = new Vector2(0.92f, 0.28f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        CreateText(panel.transform, "NameText", "Speaker", font, 32f, new Color(1f, 0.78f, 0.2f),
            new Vector2(0.5f, 0.78f), new Vector2(800f, 50f), TextAlignmentOptions.Left);
        CreateText(panel.transform, "LineText", "Dialogue line", font, 28f, Color.white,
            new Vector2(0.5f, 0.45f), new Vector2(1400f, 90f), TextAlignmentOptions.Left);
        CreateText(panel.transform, "Prompt action", "Continue", font, 22f, new Color(0.8f, 0.8f, 0.85f),
            new Vector2(0.5f, 0.12f), new Vector2(400f, 36f), TextAlignmentOptions.Right);
        CreateText(panel.transform, "Line progress", "1 / 1", font, 22f, new Color(0.8f, 0.8f, 0.85f),
            new Vector2(0.5f, 0.12f), new Vector2(400f, 36f), TextAlignmentOptions.Left);

        panel.SetActive(false);
        return canvasObject;
    }

    private static DialogueManager CreateDialogueManager(GameObject dialogueCanvas)
    {
        if (!dialogueCanvas) return null;

        GameObject managerObject = CreateChild("DialogueManager", systems);
        DialogueManager manager = managerObject.AddComponent<DialogueManager>();
        manager.lines = new DialogueLine[0];
        manager.playOnStart = false;
        manager.startDelay = 0.5f;
        manager.typingSpeed = 0.03f;
        manager.playerMovementScript = "PlayerController";
        manager.playerIdleState = "Idle";
        manager.playerRunParameter = "SpeedAnimation";

        manager.dialogueBox = FindDeep(dialogueCanvas.transform, "DialogueBox")?.gameObject;
        manager.nameText = FindText(dialogueCanvas.transform, "NameText");
        manager.lineText = FindText(dialogueCanvas.transform, "LineText");

        SetPrivate(manager, "advanceText",
            FindText(dialogueCanvas.transform, "Prompt action") ??
            FindText(dialogueCanvas.transform, "E prompt"));
        SetPrivate(manager, "lineProgress", FindText(dialogueCanvas.transform, "Line progress"));

        return manager;
    }

    private static void CreateCompleteUI(TMP_FontAsset font, out GameObject panel, out TMP_Text stats, out Button playAgain)
    {
        GameObject canvasObject = CreateCanvas("CompleteCanvas", 30);
        panel = CreatePanel(canvasObject.transform, "CompletePanel", new Color(0.03f, 0.04f, 0.08f, 0.94f));

        CreateText(panel.transform, "Title", "LEVEL 1 COMPLETE!", font, 74f,
            new Color(1f, 0.76f, 0.16f), new Vector2(0.5f, 0.72f), new Vector2(1500f, 130f),
            TextAlignmentOptions.Center);
        CreateText(panel.transform, "Subtitle", "Asfour has his powers and the shopkeeper is safe.", font, 32f,
            Color.white, new Vector2(0.5f, 0.57f), new Vector2(1400f, 80f), TextAlignmentOptions.Center);

        stats = CreateText(panel.transform, "Stats", "Grape  0 / 1\nStreet Thugs  0 / 2", font, 28f,
            new Color(0.82f, 0.72f, 1f), new Vector2(0.5f, 0.42f), new Vector2(700f, 110f),
            TextAlignmentOptions.Center);

        playAgain = CreateButton(panel.transform, "Play Again", "PLAY AGAIN", font, new Vector2(0.5f, 0.22f));
        panel.SetActive(false);
    }

    private static void CreatePauseUI(TMP_FontAsset font, out GameObject panel)
    {
        GameObject canvasObject = CreateCanvas("PauseCanvas", 40);
        panel = CreatePanel(canvasObject.transform, "PausePanel", new Color(0.02f, 0.03f, 0.06f, 0.86f));

        CreateText(panel.transform, "Title", "PAUSED", font, 72f, new Color(1f, 0.76f, 0.16f),
            new Vector2(0.5f, 0.58f), new Vector2(900f, 130f), TextAlignmentOptions.Center);
        CreateText(panel.transform, "Hint", "Press Esc to resume", font, 28f, Color.white,
            new Vector2(0.5f, 0.45f), new Vector2(900f, 60f), TextAlignmentOptions.Center);

        panel.SetActive(false);
    }

    private static void CreateEventSystem()
    {
        GameObject eventSystem = CreateChild("EventSystem", systems);
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    private static AudioManager CreateAudioManager()
    {
        GameObject audioObject = CreateChild("AudioManager", systems);
        AudioSource music = audioObject.AddComponent<AudioSource>();
        AudioSource sfx = audioObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        sfx.playOnAwake = false;
        sfx.volume = 0.8f;

        AudioManager manager = audioObject.AddComponent<AudioManager>();
        SetPrivate(manager, "musicSource", music);
        SetPrivate(manager, "sfxSource", sfx);
        return manager;
    }

    private static RuntimeAnimatorController CreateAsfourController()
    {
        const string path = "Assets/Characters/Asfour/Animations/Asfour_Level1.controller";
        AssetDatabase.DeleteAsset(path);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("SpeedAnimation", AnimatorControllerParameterType.Float);
        controller.AddParameter("GroundAnimation", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Punch", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = AddState(machine, "Idle", "Assets/Characters/Asfour/Animations/idle.anim");
        AnimatorState run = AddState(machine, "Run", "Assets/Characters/Asfour/Animations/run.anim");
        AnimatorState jump = AddState(machine, "Jump", "Assets/Characters/Asfour/Animations/jump.anim");
        AnimatorState punch = AddState(machine, "Punch", "Assets/Characters/Asfour/Animations/attack.anim");
        AnimatorState hurt = AddState(machine, "Hurt", "Assets/Characters/Asfour/Animations/hurt.anim");
        AnimatorState knockout = AddState(machine, "Knockout", "Assets/Characters/Asfour/Animations/hurt.anim");

        machine.defaultState = idle;

        AddTransition(idle, run, "SpeedAnimation", AnimatorConditionMode.Greater, 0.1f);
        AddTransition(run, idle, "SpeedAnimation", AnimatorConditionMode.Less, 0.1f);

        AnimatorStateTransition toJump = machine.AddAnyStateTransition(jump);
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "GroundAnimation");
        ConfigureInstant(toJump);
        toJump.canTransitionToSelf = false;

        AnimatorStateTransition toIdle = jump.AddTransition(idle);
        toIdle.AddCondition(AnimatorConditionMode.If, 0f, "GroundAnimation");
        ConfigureInstant(toIdle);

        AnimatorStateTransition toPunch = machine.AddAnyStateTransition(punch);
        toPunch.AddCondition(AnimatorConditionMode.If, 0f, "Punch");
        ConfigureInstant(toPunch);
        AddReturnTransition(punch, idle);

        AnimatorStateTransition toHurt = machine.AddAnyStateTransition(hurt);
        toHurt.AddCondition(AnimatorConditionMode.If, 0f, "Hurt");
        ConfigureInstant(toHurt);
        AddReturnTransition(hurt, idle);

        AssetDatabase.SaveAssets();
        return controller;
    }

    private static RuntimeAnimatorController CreateStreetThugController()
    {
        const string path = "Assets/Characters/StreetThug/Animations/StreetThug_Level1.controller";
        AssetDatabase.DeleteAsset(path);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Strike", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idle = AddState(machine, "Idle", "Assets/Characters/StreetThug/Animations/idle/e1-street-thug-idle.anim");
        AnimatorState walk = AddState(machine, "Walk", "Assets/Characters/StreetThug/Animations/walk/e1-street-thug-walk.anim");
        AnimatorState strike = AddState(machine, "Strike", "Assets/Characters/StreetThug/Animations/punch/e1-street-thug-punch.anim");
        AnimatorState hurt = AddState(machine, "Hurt", "Assets/Characters/StreetThug/Animations/hurt/e1-street-thug-hurt.anim");
        AnimatorState die = AddState(machine, "Die", "Assets/Characters/StreetThug/Animations/knockout/e1-street-thug-knockout.anim");

        machine.defaultState = idle;

        AnimatorStateTransition toWalk = idle.AddTransition(walk);
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "isWalking");
        ConfigureInstant(toWalk);

        AnimatorStateTransition toIdle = walk.AddTransition(idle);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "isWalking");
        ConfigureInstant(toIdle);

        AnimatorStateTransition toStrike = machine.AddAnyStateTransition(strike);
        toStrike.AddCondition(AnimatorConditionMode.If, 0f, "Strike");
        ConfigureInstant(toStrike);
        AddReturnTransition(strike, idle);

        AnimatorStateTransition toHurt = machine.AddAnyStateTransition(hurt);
        toHurt.AddCondition(AnimatorConditionMode.If, 0f, "Hurt");
        ConfigureInstant(toHurt);
        AddReturnTransition(hurt, idle);

        AnimatorStateTransition toDie = machine.AddAnyStateTransition(die);
        toDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
        ConfigureInstant(toDie);

        AnimationClip punchClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
            "Assets/Characters/StreetThug/Animations/punch/e1-street-thug-punch.anim");
        AddStrikeEvent(punchClip);

        AssetDatabase.SaveAssets();
        return controller;
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, string clipPath)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (!state.motion) Debug.LogError("[Level01Builder] Missing clip for state " + name + ": " + clipPath);
        return state;
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, string parameter,
        AnimatorConditionMode mode, float threshold)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.AddCondition(mode, threshold, parameter);
        ConfigureInstant(transition);
    }

    private static void AddReturnTransition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = true;
        transition.exitTime = 0.9f;
        transition.duration = 0f;
    }

    private static void ConfigureInstant(AnimatorStateTransition transition)
    {
        transition.hasExitTime = false;
        transition.exitTime = 0f;
        transition.duration = 0f;
    }

    private static void AddStrikeEvent(AnimationClip clip)
    {
        if (!clip) return;

        AnimationEvent[] events = AnimationUtility.GetAnimationEvents(clip);
        foreach (AnimationEvent animationEvent in events)
            if (animationEvent.functionName == "DealStrikeDamage") return;

        AnimationEvent strike = new AnimationEvent
        {
            time = Mathf.Max(0.05f, clip.length * 0.4f),
            functionName = "DealStrikeDamage"
        };

        AnimationEvent[] updated = new AnimationEvent[events.Length + 1];
        events.CopyTo(updated, 0);
        updated[events.Length] = strike;

        AnimationUtility.SetAnimationEvents(clip, updated);
        EditorUtility.SetDirty(clip);
    }

    private static void EnsureBuildSettings()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene scene in scenes)
            if (scene.path == ScenePath) return;

        EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[scenes.Length + 1];
        updated[0] = new EditorBuildSettingsScene(ScenePath, true);
        scenes.CopyTo(updated, 1);
        EditorBuildSettings.scenes = updated;
    }

    private static GameObject CreateCanvas(string name, int sortingOrder)
    {
        GameObject canvasObject = CreateUiObject(name, uiRoot);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvasObject;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject panel = CreateUiObject(name, parent);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = panel.AddComponent<Image>();
        image.color = color;
        return panel;
    }

    private static TMP_Text CreateText(Transform parent, string name, string text, TMP_FontAsset font,
        float size, Color color, Vector2 anchor, Vector2 sizeDelta, TextAlignmentOptions alignment)
    {
        GameObject textObject = CreateUiObject(name, parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = sizeDelta;
        rect.anchoredPosition = Vector2.zero;

        TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        return label;
    }

    private static Button CreateButton(Transform parent, string name, string labelText, TMP_FontAsset font,
        Vector2 anchor)
    {
        GameObject buttonObject = CreateUiObject(name, parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.sizeDelta = new Vector2(340f, 82f);
        rect.anchoredPosition = Vector2.zero;

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.96f, 0.63f, 0.05f, 1f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;

        CreateText(buttonObject.transform, "Label", labelText, font, 30f, new Color(0.12f, 0.08f, 0.02f),
            new Vector2(0.5f, 0.5f), new Vector2(320f, 70f), TextAlignmentOptions.Center);
        return button;
    }

    private static GameObject CreateChild(string name, Transform parent)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static GameObject CreateUiObject(string name, Transform parent)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child;
    }

    private static GameObject CreateSprite(string name, string path, Transform parent, Vector3 position,
        float scale, int order, string spriteName = null)
    {
        Sprite sprite = LoadSprite(path, spriteName);
        return CreateSprite(name, sprite, parent, position, scale, order);
    }

    private static GameObject CreateSprite(string name, Sprite sprite, Transform parent, Vector3 position,
        float scale, int order)
    {
        if (!sprite) return null;

        GameObject spriteObject = CreateChild(name, parent);
        spriteObject.transform.localPosition = position;
        spriteObject.transform.localScale = Vector3.one * scale;

        SpriteRenderer renderer = spriteObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = order;
        return spriteObject;
    }

    private static GameObject CreateProp(string name, string path, Transform parent, float x, float bottomY,
        float scale, int order, bool collider, bool groundLayer, string spriteName = null)
    {
        Sprite sprite = LoadSprite(path, spriteName);
        if (!sprite) return null;

        float y = bottomY - sprite.bounds.min.y * scale;
        GameObject prop = CreateSprite(name, sprite, parent, new Vector3(x, y, 0f), scale, order);
        if (!prop) return null;

        if (collider)
        {
            BoxCollider2D box = prop.AddComponent<BoxCollider2D>();
            box.size = sprite.bounds.size;
            box.offset = sprite.bounds.center;
            if (groundLayer) prop.layer = LayerMask.NameToLayer("Ground");
        }

        return prop;
    }

    private static GameObject CreatePrompt(string name, Transform parent, Vector3 position)
    {
        GameObject prompt = CreateSprite(name, "Assets/UI/Sprites/Level 01/Interact E.png",
            parent, position, 1f, 20);
        if (prompt) prompt.SetActive(false);
        return prompt;
    }

    private static Sprite LoadSprite(string path, string namePart = null)
    {
        foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite && (string.IsNullOrEmpty(namePart) || sprite.name.Contains(namePart)))
                return sprite;
        }

        Sprite single = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (single) return single;

        Debug.LogError("[Level01Builder] Missing sprite: " + path + " (" + namePart + ")");
        return null;
    }

    private static AnimationClip LoadClip(string path)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip) Debug.LogError("[Level01Builder] Missing clip: " + path);
        return clip;
    }

    private static AudioClip LoadAudio(string path)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (!clip) Debug.LogError("[Level01Builder] Missing audio clip: " + path);
        return clip;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (!root) return null;
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
    }

    private static TMP_Text FindText(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        return found ? found.GetComponent<TMP_Text>() : null;
    }

    private static void SetPrivate(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty serializedProperty = serialized.FindProperty(property);
        if (serializedProperty == null) return;
        serializedProperty.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPrivateFloat(UnityEngine.Object target, string property, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty serializedProperty = serialized.FindProperty(property);
        if (serializedProperty == null) return;
        serializedProperty.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPrivateVector2(UnityEngine.Object target, string property, Vector2 value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty serializedProperty = serialized.FindProperty(property);
        if (serializedProperty == null) return;
        serializedProperty.vector2Value = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPrivateEnum(UnityEngine.Object target, string property, int index)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty serializedProperty = serialized.FindProperty(property);
        if (serializedProperty == null) return;
        serializedProperty.enumValueIndex = index;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
