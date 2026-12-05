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
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public static class Level1MockupBuilder
{
    private const string LabScenePath = "Assets/Scenes/Level01.unity";
    private const string MarketScenePath = "Assets/Scenes/Level01_Market.unity";
    private const string UiPrefabPath = "Assets/Prefabs/UI/Level1 UI.prefab";
    private const float GroundY = 0f;

    private static Transform world;
    private static Transform gameplay;
    private static Transform systems;
    private static Transform uiRoot;

    [MenuItem("Tools/Einab/Build Level 1 From Mockup")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Level1Mockup] Exit Play Mode first.");
            return;
        }

        try
        {
            EnsureUiPrefab();
            BuildLabScene();
            BuildMarketScene();
            EnsureBuildSettings();
            EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
            Debug.Log("[Level1Mockup] Level 1 lab and market scenes built.");
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[Level1Mockup] " + exception);
        }
    }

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
        CreateCheckpoint("Lab Checkpoint", 1.9f);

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

    private static void BuildMarketScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject root = new GameObject("Level01_Market");
        world = CreateChild("World", root.transform).transform;
        gameplay = CreateChild("Gameplay", root.transform).transform;
        systems = CreateChild("Systems", root.transform).transform;
        uiRoot = CreateChild("UI", root.transform).transform;

        AnimationSet hero = CreateHeroAnimations();
        GameObject player = CreatePlayer(gameplay, hero.controller, hero.controller, hero.idle, hero.idle);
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

        CreateSceneBackdrop("Market Backdrop",
            "Assets/Environment/Backgrounds/Level 01/Market Background Provided.png",
            "Assets/Environment/Backgrounds/Level 01/Market Sky Fill.png",
            49.22f, 132f, new Color(0.42f, 0.75f, 0.96f));
        CreateTilemap(false);
        CreateGround("Street Ground Left", -1f, 19.84f);
        CreateGround("Street Ground Right", 21.88f, 50f);
        CreateBoundaryWalls(-0.85f, 49.55f);
        CreatePit("Market Street Pit", 20.86f, 2.15f, 2.8f, "Assets/Environment/Props/Level 01/Market Pit.png");

        GameObject stall = CreateProp("Om Sabah Stall", "Assets/Environment/Props/Level 01/Jujube Market Stall.png",
            world, 4.45f, GroundY, 1.15f, 3, false, false);
        CreateSign("Jujube Sign", "Assets/Environment/Props/Level 01/Sign Jujube.png",
            world, 4.45f, 2.75f, 0.62f, 35);
        CreateSign("Om Sabah Sign", "Assets/Environment/Props/Level 01/Sign Om Sabah.png",
            world, 4.2f, 3.15f, 0.55f, 36);
        CreateProp("Broken Crate A", "Assets/Environment/Props/Level 01/Market Crate.png",
            world, 5.9f, GroundY, 0.9f, 5, false, false);
        CreateProp("Broken Crate B", "Assets/Environment/Props/Level 01/Market Crate.png",
            world, 6.1f, GroundY, 0.8f, 5, false, false);

        GameObject om = CreateOmSabah(4.2f);
        GameObject omPrompt = om ? CreatePrompt("Om Sabah Prompt", om.transform, new Vector3(0f, 2.0f, 0f)) : null;
        Animator omAnimator = om ? om.GetComponent<Animator>() : null;

        GameObject thugObject = CreateBlueThug(8.28f);
        EnemyHealth thug = thugObject ? thugObject.GetComponent<EnemyHealth>() : null;
        GuardLogic thugGuard = thugObject ? thugObject.GetComponent<GuardLogic>() : null;
        GameObject thugWarning = thugObject ? FindDeep(thugObject.transform, "Attack Warning")?.gameObject : null;

        CreateProp("Cafe Stall", "Assets/Environment/Props/Level 01/Cafe Stall.png",
            world, 11.1f, GroundY, 1.05f, 3, false, false);
        CreateSign("Cafe Sign", "Assets/Environment/Props/Level 01/Sign Cafe.png",
            world, 11.1f, 2.45f, 0.5f, 35);

        GameObject crateObject = CreateCarryCrate(12.81f);
        CarryCrate crate = crateObject ? crateObject.GetComponent<CarryCrate>() : null;

        CreateCheckpoint("Crate Checkpoint", 16.95f);
        CreateAwning("Awning One", "Assets/Environment/Props/Level 01/Awning Red.png",
            18.36f, 1.66f, 1.15f);
        CreateAwning("Awning Two", "Assets/Environment/Props/Level 01/Awning Red.png",
            22.59f, 1.41f, 0.47f);
        CreateCheckpoint("Parkour Checkpoint", 24.05f);
        CreateLowAwning(25.97f);
        CreateProp("Market Cart Decor", "Assets/Environment/Props/Level 01/Produce Cart.png",
            world, 15.0f, GroundY, 0.9f, 4, false, false);

        GameObject basketObject = new GameObject("Basket Thrower");
        basketObject.transform.SetParent(gameplay, false);
        basketObject.transform.position = new Vector3(29.6f, 1.2f, 0f);
        BasketThrower basketThrower = basketObject.AddComponent<BasketThrower>();
        basketThrower.basketSprite = LoadSprite("Assets/Environment/Props/Level 01/Basket.png");
        basketThrower.origin = basketObject.transform;
        basketThrower.interval = 2.6f;
        basketThrower.speed = -5.2f;

        CreatePuzzleStep(30.82f);
        GameObject pinObject = CreatePin(30.31f);
        PuzzlePin pin = pinObject ? pinObject.GetComponent<PuzzlePin>() : null;
        EnemyHealth pinHealth = pinObject ? pinObject.GetComponent<EnemyHealth>() : null;
        GameObject pinPrompt = pinObject ? CreatePrompt("Pin Prompt", pinObject.transform, new Vector3(0f, 0.95f, 0f)) : null;

        GameObject leverObject = CreateLever(31.41f);
        SpriteRenderer leverRenderer = leverObject ? leverObject.GetComponent<SpriteRenderer>() : null;
        GameObject leverPrompt = leverObject ? CreatePrompt("Lever Prompt", leverObject.transform, new Vector3(0f, 1.0f, 0f)) : null;

        Gate innerGate = CreateGate("Old Souk Gate", 32.61f, 1.35f,
            "Assets/Environment/Props/Level 01/Souk Gate Closed.png",
            "Assets/Environment/Props/Level 01/Souk Gate Open.png");
        CreateSign("Old Souk Sign", "Assets/Environment/Props/Level 01/Sign Old Souk.png",
            world, 32.61f, 2.9f, 0.62f, 35);

        GameObject bossCheckpoint = CreateCheckpoint("Boss Checkpoint", 33.3f);

        CreateProp("Arena Crates A", "Assets/Environment/Props/Level 01/Market Crate.png",
            world, 34.2f, GroundY, 1.0f, 4, false, false);
        CreateProp("Arena Crates B", "Assets/Environment/Props/Level 01/Market Crate.png",
            world, 34.2f, GroundY + 0.84f, 1.0f, 4, false, false);
        CreateProp("Arena Crates C", "Assets/Environment/Props/Level 01/Market Crate.png",
            world, 41.0f, GroundY, 1.0f, 4, false, false);

        GameObject bossObject = CreateBoss(37.34f, player);
        EnemyHealth bossHealth = bossObject ? bossObject.GetComponent<EnemyHealth>() : null;
        CrateCrusherBoss boss = bossObject ? bossObject.GetComponent<CrateCrusherBoss>() : null;
        MiniBossHealthBar bossBar = bossObject ? bossObject.GetComponentInChildren<MiniBossHealthBar>(true) : null;
        CreateSign("Boss Sign", "Assets/Environment/Props/Level 01/Sign Crate Crusher.png",
            world, 37.34f, 3.15f, 0.7f, 36);

        GameObject cartObject = CreateCart(43.44f);
        GameObject cartPrompt = cartObject ? CreatePrompt("Cart Prompt", cartObject.transform, new Vector3(0f, 1.6f, 0f)) : null;
        GameObject parcelObject = CreateProp("Scorpion Parcel", "Assets/Environment/Props/Level 01/Scorpion Parcel.png",
            world, 45.31f, GroundY, 0.9f, 8, false, false);
        GameObject parcelPrompt = parcelObject ? CreatePrompt("Parcel Prompt", parcelObject.transform, new Vector3(0f, 1.0f, 0f)) : null;

        Gate finalGate = CreateGate("Level 2 Gate", 47.66f, 1.35f,
            "Assets/Environment/Props/Level 01/Souk Gate Closed.png",
            "Assets/Environment/Props/Level 01/Souk Gate Open.png");
        GameObject finalPrompt = CreatePrompt("Final Gate Prompt", finalGate ? finalGate.transform : null,
            new Vector3(0f, 2.4f, 0f));
        CreateSign("Level 2 Sign", "Assets/Environment/Props/Level 01/Sign Level 2.png",
            world, 47.66f, 3.25f, 0.68f, 36);

        CreateCheckpoint("Market Checkpoint", 1.2f);

        GameObject managerObject = CreateChild("Level1MarketManager", systems);
        Level1MarketManager manager = managerObject.AddComponent<Level1MarketManager>();
        manager.player = player.transform;
        manager.controller = controller;
        manager.health = health;
        manager.abilities = abilities;
        manager.animator = animator;
        manager.playerRenderer = playerRenderer;
        manager.heroController = hero.controller;
        manager.heroSprite = hero.idle;
        manager.hud = ui.hud;
        manager.dialogue = dialogue;
        manager.hintText = ui.hintText;
        manager.hintPanel = ui.hintPanel;
        manager.pausePanel = ui.pausePanel;
        manager.transitionPanel = ui.transition;
        manager.healthTrack = LoadSprite("Assets/UI/Sprites/Level 01/Player Health Track 3.png");
        manager.healthFill = LoadSprite("Assets/UI/Sprites/Level 01/Player Health 3.png");
        manager.omSabahPortrait = LoadSprite("Assets/Characters/Level 01/Om Sabah/Om Sabah Portrait.png");
        manager.asfourPortrait = LoadSprite("Assets/Characters/Asfour/Civilian/Asfour Civilian Portrait.png");
        manager.cameraFollow = camera;
        manager.audioManager = audio;
        manager.marketMusic = LoadAudio("Assets/Audio/Music/Level 05/Market Streets.wav");
        manager.punchClip = LoadAudio("Assets/Audio/SFX/Level 01/Basic Punch.wav");
        manager.hitClip = LoadAudio("Assets/Audio/SFX/Level 01/Hit.wav");
        manager.checkpointClip = LoadAudio("Assets/Audio/SFX/Level 01/Checkpoint.wav");
        manager.gateClip = LoadAudio("Assets/Audio/SFX/Level 05/Shop Shutter Opens.wav");
        manager.victoryClip = LoadAudio("Assets/Audio/SFX/Level 07/Victory.wav");
        manager.fallClip = LoadAudio("Assets/Audio/SFX/Level 01/Fall.wav");
        manager.omSabah = om ? om.transform : null;
        manager.omSabahAnimator = omAnimator;
        manager.omSabahPrompt = omPrompt;
        manager.thug = thug;
        manager.thugGuard = thugGuard;
        manager.thugRenderer = thugObject ? thugObject.GetComponent<SpriteRenderer>() : null;
        manager.thugWarning = thugWarning;
        manager.crate = crate;
        manager.basketThrower = basketThrower;
        manager.pin = pin;
        manager.pinHealth = pinHealth;
        manager.pinPrompt = pinPrompt;
        manager.lever = leverObject ? leverObject.transform : null;
        manager.leverRenderer = leverRenderer;
        manager.leverUp = LoadSprite("Assets/Environment/Props/Level 01/Lever Up.png");
        manager.leverDown = LoadSprite("Assets/Environment/Props/Level 01/Lever Down.png");
        manager.leverPrompt = leverPrompt;
        manager.innerGate = innerGate;
        manager.bossHealth = bossHealth;
        manager.boss = boss;
        manager.bossBar = bossBar;
        manager.cart = cartObject ? cartObject.transform : null;
        manager.cartPrompt = cartPrompt;
        manager.parcel = parcelObject ? parcelObject.transform : null;
        manager.parcelPrompt = parcelPrompt;
        manager.finalGate = finalGate;
        manager.finalPrompt = finalPrompt;
        manager.bossCheckpoint = bossCheckpoint ? bossCheckpoint.transform : null;

        SetPrivateObject(health, "hud", ui.hud);
        SetPrivateObject(health, "spriteRenderer", playerRenderer);
        SetPrivateInt(health, "maxHealth", 3);
        SetPrivateObject(abilities, "airPunchSprite", null);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, MarketScenePath);
        AssetDatabase.SaveAssets();
    }

    private static AnimationSet CreateCivilianAnimations()
    {
        string root = "Assets/Characters/Asfour/Civilian";
        Sprite[] idle = EnsureSpriteSheet(root + "/Sprites/Asfour Civilian Idle.png", 4);
        Sprite[] walk = EnsureSpriteSheet(root + "/Sprites/Asfour Civilian Walk.png", 6);
        Sprite[] jump = EnsureSpriteSheet(root + "/Sprites/Asfour Civilian Jump.png", 3);
        Sprite[] punch = EnsureSpriteSheet(root + "/Sprites/Asfour Civilian Punch.png", 4);
        Sprite[] crouch = EnsureSpriteSheet(root + "/Sprites/Asfour Civilian Crouch.png", 2);
        Sprite[] hurt = EnsureSpriteSheet(root + "/Sprites/Asfour Civilian Hurt.png", 3);
        Sprite[] ko = EnsureSpriteSheet(root + "/Sprites/Asfour Civilian Knockout.png", 5);

        string dir = root + "/Animations";
        EnsureFolder(dir);
        AnimationClip idleClip = CreateClip(dir + "/Civilian Idle.anim", idle, 4f, true);
        AnimationClip walkClip = CreateClip(dir + "/Civilian Walk.anim", walk, 8f, true);
        AnimationClip jumpClip = CreateClip(dir + "/Civilian Jump.anim", jump, 6f, true);
        AnimationClip punchClip = CreateClip(dir + "/Civilian Punch.anim", punch, 10f, false);
        AnimationClip crouchClip = CreateClip(dir + "/Civilian Crouch.anim", crouch, 4f, true);
        AnimationClip hurtClip = CreateClip(dir + "/Civilian Hurt.anim", hurt, 8f, false);
        AnimationClip koClip = CreateClip(dir + "/Civilian Knockout.anim", ko, 8f, false);

        string controllerPath = root + "/Asfour Civilian.controller";
        RuntimeAnimatorController controller = CreateCharacterController(controllerPath,
            idleClip, walkClip, jumpClip, punchClip, crouchClip, hurtClip, koClip);
        return new AnimationSet { controller = controller, idle = idle.Length > 0 ? idle[0] : null };
    }

    private static AnimationSet CreateHeroAnimations()
    {
        EnsureHeroPixelsPerUnit();
        string root = "Assets/Characters/EinabMan/Animation";
        AnimationClip idleClip = LoadClip(root + "/Idle/Idle.anim");
        AnimationClip runClip = LoadClip(root + "/Run/Run.anim");
        AnimationClip jumpClip = LoadClip(root + "/HighJump/JumpFall.anim");
        AnimationClip punchClip = LoadClip(root + "/BasicPunch/BasicPunch.anim");
        AnimationClip hurtClip = LoadClip(root + "/Hurt/Hurt.anim");
        AnimationClip koClip = LoadClip(root + "/Knockout/Knockout.anim");

        string dir = root + "/Crouch";
        EnsureFolder(dir);
        Sprite[] crouchFrames = EnsureSpriteSheet(dir + "/Einab Crouch Sheet.png", 3, 128f, 0f);
        AnimationClip crouchClip = CreateClip(dir + "/Einab Crouch.anim", crouchFrames, 6f, true);

        string controllerPath = root + "/EinabMan_Level1.controller";
        RuntimeAnimatorController controller = CreateCharacterController(controllerPath,
            idleClip, runClip, jumpClip, punchClip, crouchClip, hurtClip, koClip);
        Sprite idleSprite = LoadSprite(root + "/Idle/Einab-Man-Idle.png");
        return new AnimationSet { controller = controller, idle = idleSprite };
    }

    private static RuntimeAnimatorController CreateCharacterController(string path,
        AnimationClip idle, AnimationClip walk, AnimationClip jump, AnimationClip punch,
        AnimationClip crouch, AnimationClip hurt, AnimationClip ko)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path)) AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("SpeedAnimation", AnimatorControllerParameterType.Float);
        controller.AddParameter("GroundAnimation", AnimatorControllerParameterType.Bool);
        controller.AddParameter("JumpVerticalSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Punch", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idleState = AddState(machine, "Idle", idle);
        AnimatorState walkState = AddState(machine, "Walk", walk);
        AnimatorState jumpState = AddState(machine, "Jump", jump);
        AnimatorState punchState = AddState(machine, "Punch", punch);
        AnimatorState crouchState = AddState(machine, "Crouch", crouch);
        AnimatorState hurtState = AddState(machine, "Hurt", hurt);
        AddState(machine, "Knockout", ko);
        machine.defaultState = idleState;

        AnimatorStateTransition idleToWalk = idleState.AddTransition(walkState);
        idleToWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "SpeedAnimation");
        Instant(idleToWalk);
        AnimatorStateTransition walkToIdle = walkState.AddTransition(idleState);
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "SpeedAnimation");
        Instant(walkToIdle);

        AnimatorStateTransition idleCrouch = idleState.AddTransition(crouchState);
        idleCrouch.AddCondition(AnimatorConditionMode.If, 0f, "Crouch");
        Instant(idleCrouch);
        AnimatorStateTransition walkCrouch = walkState.AddTransition(crouchState);
        walkCrouch.AddCondition(AnimatorConditionMode.If, 0f, "Crouch");
        Instant(walkCrouch);
        AnimatorStateTransition crouchIdle = crouchState.AddTransition(idleState);
        crouchIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "Crouch");
        Instant(crouchIdle);

        AnimatorStateTransition toJump = machine.AddAnyStateTransition(jumpState);
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "GroundAnimation");
        Instant(toJump);
        toJump.canTransitionToSelf = false;
        AnimatorStateTransition fromJump = jumpState.AddTransition(idleState);
        fromJump.AddCondition(AnimatorConditionMode.If, 0f, "GroundAnimation");
        Instant(fromJump);

        AddAnyTrigger(machine, punchState, "Punch", idleState);
        AddAnyTrigger(machine, hurtState, "Hurt", idleState);
        AssetDatabase.SaveAssets();
        return controller;
    }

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
        movement.jumpHeight = 8.5f;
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
            body.gravityScale = 2f;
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

    private static void SetHudHealthSprites(EinabHud hud)
    {
        if (!hud) return;
        hud.SetHealthBarSprites(
            LoadSprite("Assets/UI/Sprites/Level 01/Player Health Track 3.png"),
            LoadSprite("Assets/UI/Sprites/Level 01/Player Health 3.png"));
    }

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
            Tile[] mid = { EnsureProvidedTile("Lab Floor Mid 1"), EnsureProvidedTile("Lab Floor Mid 2") };
            for (int x = -1; x <= 35; x++)
            {
                if (x == 4 || x == 5) continue;
                Tile topTile = top[Mathf.Abs(x) % top.Length];
                Tile midTile = mid[Mathf.Abs(x) % mid.Length];
                if (topTile) tilemap.SetTile(new Vector3Int(x, -1, 0), topTile);
                if (midTile) tilemap.SetTile(new Vector3Int(x, -2, 0), midTile);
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

    private static void CreateBoundaryWalls(float leftX, float rightX)
    {
        CreateBoundary("Left Boundary", leftX);
        CreateBoundary("Right Boundary", rightX);
    }

    private static void CreateBoundary(string name, float x)
    {
        GameObject wall = CreateChild(name, world);
        wall.layer = LayerMask.NameToLayer("Ground");
        wall.transform.position = new Vector3(x, 2f, 0f);
        BoxCollider2D box = wall.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.5f, 9f);
    }

    private static void CreateGround(string name, float minX, float maxX)
    {
        GameObject obj = CreateChild(name, world);
        obj.layer = LayerMask.NameToLayer("Ground");
        obj.transform.position = new Vector3((minX + maxX) * 0.5f, -0.5f, 0f);
        BoxCollider2D collider = obj.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(maxX - minX, 1f);
    }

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

    private static void AddBaseCollider(GameObject obj, float width, float height)
    {
        if (!obj) return;
        obj.layer = LayerMask.NameToLayer("Ground");
        BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width / obj.transform.localScale.x, height / obj.transform.localScale.y);
        box.offset = new Vector2(0f, height * 0.5f / obj.transform.localScale.y);
    }

    private static void CreateAwning(string name, string path, float x, float topY, float scale)
    {
        Sprite sprite = LoadSprite(path);
        if (!sprite) return;
        float width = sprite.bounds.size.x * scale;
        float height = sprite.bounds.size.y * scale;
        GameObject visual = CreateProp(name, path, world, x, topY - height, scale, 6, false, false);
        CreatePlatformCollider(name + " Collider", x, topY, width, 0.18f);
    }

    private static void CreateLowAwning(float x)
    {
        CreateProp("Low Awning", "Assets/Environment/Props/Level 01/Low Awning.png",
            world, x, 0.9f, 0.68f, 6, false, false);
        GameObject collider = CreateChild("Low Awning Collider", world);
        collider.layer = LayerMask.NameToLayer("Ground");
        collider.transform.position = new Vector3(x, 1.5f, 0f);
        BoxCollider2D box = collider.AddComponent<BoxCollider2D>();
        box.size = new Vector2(3.85f, 1.0f);
    }

    private static void CreatePlatformCollider(string name, float x, float topY, float width, float thickness)
    {
        GameObject obj = CreateChild(name, world);
        obj.layer = LayerMask.NameToLayer("Ground");
        obj.transform.position = new Vector3(x, topY - thickness * 0.5f, 0f);
        BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
        box.size = new Vector2(width, thickness);
    }

    private static void CreatePuzzleStep(float x)
    {
        GameObject step = CreateProp("Puzzle Step", "Assets/Environment/Props/Level 01/Puzzle Step.png",
            world, x, GroundY, 1f, 6, false, false);
        if (!step) return;
        step.layer = LayerMask.NameToLayer("Ground");
        BoxCollider2D box = step.AddComponent<BoxCollider2D>();
        box.size = new Vector2(2.4f, 0.68f);
        box.offset = new Vector2(0f, 0.34f);
    }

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

    private static GameObject CreateOmSabah(float x)
    {
        Sprite sprite = LoadSprite("Assets/Characters/Level 01/Om Sabah/Om Sabah Idle.png");
        if (!sprite) return null;
        GameObject obj = CreateChild("Om Sabah", gameplay);
        obj.transform.position = new Vector3(x,
            GroundY - (sprite.bounds.min.y + VisibleBottomGap(sprite)), 0f);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 22;
        Animator animator = obj.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Characters/Level 01/Om Sabah/Om Sabah.controller");
        FacePlayer face = obj.AddComponent<FacePlayer>();
        face.spriteFacesRight = true;
        return obj;
    }

    private static GameObject CreateBlueThug(float x)
    {
        Sprite sprite = LoadSprite("Assets/Characters/Level 01/Blue Thug/Blue Thug Idle.png");
        if (!sprite) return null;
        GameObject obj = CreateChild("Blue Thug", gameplay);
        obj.transform.position = new Vector3(x,
            GroundY - (sprite.bounds.min.y + VisibleBottomGap(sprite)), 0f);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 20;

        Animator animator = obj.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Characters/Level 01/Blue Thug/Blue Thug.controller");

        Rigidbody2D body = obj.AddComponent<Rigidbody2D>();
        body.gravityScale = 1f;
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D collider = obj.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(0.75f, 1.55f);
        collider.offset = new Vector2(0f, 0.78f);

        EnemyHealth health = obj.AddComponent<EnemyHealth>();
        health.maxHealth = 2;
        health.ConfigureHealth(2);
        health.hurtRecoveryDuration = 0.4f;

        GuardLogic guard = obj.AddComponent<GuardLogic>();
        guard.moveSpeed = 1.3f;
        guard.chaseRange = 5.5f;
        guard.attackRange = 0.9f;
        guard.attackCooldown = 2.8f;
        guard.strikeDuration = 0.8f;
        guard.isActive = true;
        guard.spriteFacesRight = true;
        guard.leftLimit = CreateLimit("Blue Thug Left", 5.9f);
        guard.rightLimit = CreateLimit("Blue Thug Right", 10.7f);

        GameObject warning = CreateChild("Attack Warning", obj.transform);
        warning.transform.localPosition = new Vector3(0f, 2.0f, 0f);
        SpriteRenderer warningRenderer = warning.AddComponent<SpriteRenderer>();
        warningRenderer.sprite = LoadSprite("Assets/UI/Sprites/Level 01/Warning.png");
        warningRenderer.sortingLayerName = "Ground";
        warningRenderer.sortingOrder = 35;
        warningRenderer.enabled = false;
        guard.warning = warningRenderer;
        return obj;
    }

    private static Transform CreateLimit(string name, float x)
    {
        GameObject limit = CreateChild(name, gameplay);
        limit.transform.position = new Vector3(x, GroundY, 0f);
        return limit.transform;
    }

    private static GameObject CreateCarryCrate(float x)
    {
        Sprite sprite = LoadSprite("Assets/Environment/Props/Level 01/Market Crate.png");
        if (!sprite) return null;
        GameObject obj = CreateChild("Carry Crate", gameplay);
        obj.transform.position = new Vector3(x, GroundY - sprite.bounds.min.y, 0f);
        obj.layer = LayerMask.NameToLayer("Ground");
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 18;
        BoxCollider2D box = obj.AddComponent<BoxCollider2D>();
        box.size = sprite.bounds.size;
        box.offset = sprite.bounds.center;
        CarryCrate carry = obj.AddComponent<CarryCrate>();
        carry.spriteRenderer = renderer;
        carry.body = box;
        carry.placementMinX = 15.31f;
        carry.placementMaxX = 16.88f;
        carry.pickupClip = LoadAudio("Assets/Audio/SFX/Level 01/Checkpoint.wav");
        carry.placeClip = LoadAudio("Assets/Audio/SFX/Level 01/Checkpoint.wav");
        GameObject prompt = CreatePrompt("Crate Prompt", obj.transform, new Vector3(0f, 0.9f, 0f));
        carry.prompt = prompt;
        return obj;
    }

    private static GameObject CreatePin(float x)
    {
        Sprite sprite = LoadSprite("Assets/Environment/Props/Level 01/Locking Pin.png");
        if (!sprite) return null;
        GameObject obj = CreateChild("Locking Pin", gameplay);
        obj.transform.position = new Vector3(x, GroundY + 0.69f, 0f);
        obj.transform.localScale = Vector3.one * 0.55f;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 22;
        BoxCollider2D collider = obj.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(0.8f, 1.0f);
        collider.offset = new Vector2(0f, 0.5f);
        EnemyHealth health = obj.AddComponent<EnemyHealth>();
        health.maxHealth = 1;
        health.ConfigureHealth(1);
        PuzzlePin pin = obj.AddComponent<PuzzlePin>();
        pin.health = health;
        pin.sprite = renderer;
        pin.hitbox = collider;
        pin.hitClip = LoadAudio("Assets/Audio/SFX/Level 01/Hit.wav");
        return obj;
    }

    private static GameObject CreateLever(float x)
    {
        Sprite sprite = LoadSprite("Assets/Environment/Props/Level 01/Lever Up.png");
        if (!sprite) return null;
        GameObject obj = CreateChild("Lever", gameplay);
        obj.transform.position = new Vector3(x, GroundY + 0.69f, 0f);
        obj.transform.localScale = Vector3.one * 0.55f;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 22;
        return obj;
    }

    private static GameObject CreateBoss(float x, GameObject player)
    {
        Sprite sprite = LoadSprite("Assets/Characters/CrateCrusher/Sprites/Crate Crusher Idle.png");
        if (!sprite) return null;
        const float bossScale = 1.2f;
        GameObject obj = CreateChild("Crate Crusher", gameplay);
        obj.transform.position = new Vector3(x,
            GroundY - (sprite.bounds.min.y + VisibleBottomGap(sprite)) * bossScale, 0f);
        obj.transform.localScale = Vector3.one * bossScale;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 25;

        Animator animator = obj.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Characters/CrateCrusher/Crate Crusher.controller");

        Rigidbody2D body = obj.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.freezeRotation = true;

        CapsuleCollider2D collider = obj.AddComponent<CapsuleCollider2D>();
        collider.size = new Vector2(1.25f, 1.8f);
        collider.offset = new Vector2(0f, 0.92f);

        EnemyHealth health = obj.AddComponent<EnemyHealth>();
        health.maxHealth = 4;
        health.ConfigureHealth(4);
        health.IsInvulnerable = true;
        health.hurtRecoveryDuration = 0.45f;

        GameObject cart = CreateChild("Crusher Cart", obj.transform);
        Sprite cartSprite = LoadSprite("Assets/Environment/Props/Level 01/Crusher Cart.png");
        if (cartSprite)
        {
            cart.transform.localPosition = new Vector3(-0.1f, -0.1f, 0f);
            cart.transform.localScale = Vector3.one * 0.72f;
            SpriteRenderer cartRenderer = cart.AddComponent<SpriteRenderer>();
            cartRenderer.sprite = cartSprite;
            cartRenderer.sortingLayerName = "Ground";
            cartRenderer.sortingOrder = 26;
            cart.SetActive(false);
        }

        GameObject crate = CreateChild("Crusher Crate", obj.transform);
        Sprite crateSprite = LoadSprite("Assets/Environment/Props/Level 01/Market Crate.png");
        if (crateSprite)
        {
            crate.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            crate.transform.localScale = Vector3.one * 1.3f;
            SpriteRenderer crateRenderer = crate.AddComponent<SpriteRenderer>();
            crateRenderer.sprite = crateSprite;
            crateRenderer.sortingLayerName = "Ground";
            crateRenderer.sortingOrder = 30;
            crate.SetActive(false);
        }

        GameObject bar = CreateChild("Boss Health Bar", obj.transform);
        bar.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        SpriteRenderer track = CreateBarPart(bar.transform, "Track",
            "Assets/Environment/Props/Level 01/Boss Bar Track.png", 34);
        SpriteRenderer fill = CreateBarPart(bar.transform, "Fill",
            "Assets/Environment/Props/Level 01/Boss Bar Fill.png", 35);
        MiniBossHealthBar barScript = bar.AddComponent<MiniBossHealthBar>();
        barScript.health = health;
        barScript.track = track;
        barScript.fill = fill;
        barScript.width = 1.44f;
        bar.SetActive(false);

        CrateCrusherBoss boss = obj.AddComponent<CrateCrusherBoss>();
        boss.health = health;
        boss.animator = animator;
        boss.body = body;
        boss.sprite = renderer;
        boss.player = player.transform;
        boss.cart = cart;
        boss.crate = crate;
        boss.crateAnchor = crate.transform;
        boss.arenaMinX = 33.65f;
        boss.arenaMaxX = 42.0f;
        boss.attackCooldown = 1.5f;
        boss.moveSpeed = 1.2f;
        return obj;
    }

    private static SpriteRenderer CreateBarPart(Transform parent, string name, string path, int order)
    {
        GameObject obj = CreateChild(name, parent);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite(path);
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = order;
        return renderer;
    }

    private static GameObject CreateCart(float x)
    {
        GameObject cart = CreateProp("Om Sabah Cart", "Assets/Environment/Props/Level 01/Produce Cart.png",
            world, x, GroundY, 1f, 6, false, false);
        if (!cart) return null;
        CreateLocalProp("Cart Jujube Crate", "Assets/Environment/Props/Level 01/Market Crate.png",
            cart.transform, new Vector3(0f, 0.56f, 0f), 0.55f, 9);
        CreateLocalProp("Cart Jujubes", "Assets/Items/Sprites/Jujube Bunch.png",
            cart.transform, new Vector3(0.05f, 1.1f, 0f), 0.6f, 10);
        return cart;
    }

    private static GameObject CreateLocalProp(string name, string path, Transform parent, Vector3 localPosition,
        float scale, int order)
    {
        Sprite sprite = LoadSprite(path);
        if (!sprite || !parent) return null;
        GameObject obj = CreateChild(name, parent);
        obj.transform.localPosition = localPosition;
        obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = order;
        return obj;
    }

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

    private static void HideDeep(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        if (found) found.gameObject.SetActive(false);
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

    private static readonly Dictionary<string, float> SpriteBottomGaps = new Dictionary<string, float>
    {
        { "Om Sabah Idle", 11f },
        { "Blue Thug Idle", 9f },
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

    private static float VisibleBottomGap(Sprite sprite)
    {
        if (!sprite) return 0f;
        return SpriteBottomGaps.TryGetValue(sprite.name, out float gap)
            ? gap / Mathf.Max(1f, sprite.pixelsPerUnit)
            : 0f;
    }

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

    private static void EnsureHeroPixelsPerUnit()
    {
        const float pixelsPerUnit = 128f;
        string[] paths =
        {
            "Assets/Characters/EinabMan/Animation/Idle/Einab-Man-Idle.png",
            "Assets/Characters/EinabMan/Animation/Run/Einab-Man-Run.png",
            "Assets/Characters/EinabMan/Animation/HighJump/Einab-Man-High-Jump.png",
            "Assets/Characters/EinabMan/Animation/BasicPunch/Einab-Man-Basic-Punch.png",
            "Assets/Characters/EinabMan/Animation/Hurt/Einab-Man-Hurt.png",
            "Assets/Characters/EinabMan/Animation/Knockout/Einab-Man-Knockout.png"
        };
        foreach (string path in paths)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer || Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)) continue;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.SaveAndReimport();
        }
    }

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

    private static Sprite[] LoadSprites(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
    }

    private static Tile LoadTile(string name)
    {
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(
            "Assets/Environment/Tilesets/Level 1 Lab and Street/Tiles/" + name + ".asset");
        if (!tile) Debug.LogError("[Level1Mockup] Missing tile: " + name);
        return tile;
    }

    private static Sprite[] EnsureSpriteSheet(string path, int columns,
        float pixelsPerUnit = 70f, float pivotY = 4f)
    {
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
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return LoadSprites(path);
    }

    private static AnimationClip CreateClip(string path, Sprite[] frames, float fps, bool loop)
    {
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path)) AssetDatabase.DeleteAsset(path);
        AnimationClip clip = new AnimationClip { frameRate = fps, name = Path.GetFileNameWithoutExtension(path) };
        List<ObjectReferenceKeyframe> keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < frames.Length; i++)
            keys.Add(new ObjectReferenceKeyframe { time = i / fps, value = frames[i] });
        if (keys.Count == 0)
            keys.Add(new ObjectReferenceKeyframe { time = 0f, value = null });
        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
    }

    private static AnimatorState AddState(AnimatorStateMachine machine, string name, AnimationClip clip)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = clip;
        return state;
    }

    private static void AddAnyTrigger(AnimatorStateMachine machine, AnimatorState state, string trigger, AnimatorState idle)
    {
        AnimatorStateTransition transition = machine.AddAnyStateTransition(state);
        transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        Instant(transition);
        transition.canTransitionToSelf = false;
        if (!idle) return;
        AnimatorStateTransition back = state.AddTransition(idle);
        back.hasExitTime = true;
        back.exitTime = 0.9f;
        back.duration = 0.02f;
    }

    private static void Instant(AnimatorStateTransition transition)
    {
        transition.hasExitTime = false;
        transition.exitTime = 0f;
        transition.duration = 0f;
    }

    private static AnimationClip LoadClip(string path)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip) Debug.LogError("[Level1Mockup] Missing clip: " + path);
        return clip;
    }

    private static AudioClip LoadAudio(string path)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    private static void EnsureFolder(string path)
    {
        if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    [MenuItem("Tools/Einab/Open Level 1 Market")]
    public static void OpenMarket()
    {
        EditorSceneManager.OpenScene(MarketScenePath, OpenSceneMode.Single);
    }

    [MenuItem("Tools/Einab/Open Level 1 Lab")]
    public static void OpenLab()
    {
        EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
    }

    [MenuItem("Tools/Einab/Fix Level 1 New Sprite Imports")]
    public static void FixNewSpriteImports()
    {
        EnsureSpriteImport("Assets/Environment/Props/Level 01/Training Dummy Broken.png", 64f, true);
        EnsureSpriteImport("Assets/Environment/Props/Level 01/Lab Pit.png", 64f, false);
        EnsureSpriteImport("Assets/Environment/Props/Level 01/Market Pit.png", 64f, false);
        AssetDatabase.SaveAssets();
        Debug.Log("[Level1Mockup] New sprite import settings applied.");
    }

    [MenuItem("Tools/Einab/Audit Level 1 Grounding")]
    public static void AuditGrounding()
    {
        AuditSceneGrounding(LabScenePath);
        AuditSceneGrounding(MarketScenePath);
    }

    private static void AuditSceneGrounding(string path)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        Debug.Log("[GroundAudit] " + scene.name);
        int checkedCount = 0;
        int issues = 0;
        int elevated = 0;
        foreach (SpriteRenderer renderer in Object.FindObjectsOfType<SpriteRenderer>(true))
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

    [MenuItem("Tools/Einab/Focus Game View")]
    public static void FocusGameView()
    {
        EditorApplication.ExecuteMenuItem("Window/General/Game");
    }

    [MenuItem("Tools/Einab/Play Level 1 Lab")]
    public static void PlayLab()
    {
        EditorSceneManager.OpenScene(LabScenePath, OpenSceneMode.Single);
        FocusGameView();
        EditorApplication.isPlaying = true;
    }

    [MenuItem("Tools/Einab/Play Level 1 Market")]
    public static void PlayMarket()
    {
        EditorSceneManager.OpenScene(MarketScenePath, OpenSceneMode.Single);
        FocusGameView();
        EditorApplication.isPlaying = true;
    }

    private static void EnsureBuildSettings()
    {
        List<string> desired = new List<string>
        {
            LabScenePath,
            MarketScenePath,
            "Assets/Scenes/Level02.unity",
            "Assets/Scenes/Level05.unity",
            "Assets/Scenes/Level06.unity",
            "Assets/Scenes/Level07.unity"
        };
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        foreach (string path in desired)
            if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)))
                scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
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
