using System.Collections.Generic;
using EinabMan.Core;
using EinabMan.Items;
using EinabMan.Player;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

public static class Level1StreetBuilder
{
    private const string ScenePath = "Assets/Scenes/Level01_Market.unity";
    private const string StreetRootName = "Street Encounters";
    private const string ShopkeeperSheet = "Assets/Characters/Level 01/Shopkeeper/Shopkeeper.png";
    private const string ShopkeeperController = "Assets/Characters/Level 01/Shopkeeper/Shopkeeper.controller";

    [MenuItem("Tools/Level 1/Build Street Rescue")]
    public static void Build()
    {
        EditorSceneManager.SaveOpenScenes();
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EnsureEventSystem();

        GameObject oldRoot = GameObject.Find(StreetRootName) ?? GameObject.Find("Level01 Street");
        if (oldRoot) Object.DestroyImmediate(oldRoot);

        var root = new GameObject(StreetRootName);
        GameObject market = GameObject.Find("Level01_Market");
        if (market) root.transform.SetParent(market.transform, false);
        EnsureShopkeeperController();

        var parkour = new GameObject("Parkour").transform;
        parkour.SetParent(root.transform, false);
        var fight = new GameObject("Fight").transform;
        fight.SetParent(root.transform, false);
        var shop = new GameObject("Shop").transform;
        shop.SetParent(root.transform, false);
        var systems = new GameObject("Systems").transform;
        systems.SetParent(root.transform, false);

        BuildParkour(parkour);
        BuildShop(shop);
        BuildFight(fight);
        BuildManager(systems);

        SetBarrierCollider();
        ConfigureCat();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Level 1] Street rescue built.");
    }

    private static void BuildParkour(Transform parent)
    {
        AddPlatform(parent, "Awning 1", "Assets/Environment/Props/Level 01/15_awning_red_white.png", 13.65f, 2.50f);
        AddPlatform(parent, "Swing Platform", "Assets/Environment/Props/Level 01/17_swing_platform.png", 16.95f, 3.05f);
        AddPlatform(parent, "Stone Cornice", "Assets/Environment/Props/Level 01/24_stone_cornice_long.png", 19.55f, 3.60f);
        AddPlatform(parent, "Stone Block", "Assets/Environment/Props/Level 01/22_stone_block_small.png", 22.10f, 4.05f);
        AddPlatform(parent, "Stone Narrow", "Assets/Environment/Props/Level 01/23_stone_block_narrow.png", 24.35f, 4.00f);
        AddPlatform(parent, "Fabric Canopy", "Assets/Environment/Props/Level 01/16_fabric_market_canopy.png", 27.05f, 3.20f);
        AddPlatform(parent, "Awning 2", "Assets/Environment/Props/Level 01/Market Awning Platform.png", 29.45f, 2.35f);

        CreateCrate(parent, "Crate A", 11.85f, 0.01f);
        CreateCrate(parent, "Crate B", 31.55f, 0.01f);

        AddLantern(parent, 15.2f, 3.0f);
        AddLantern(parent, 25.0f, 2.8f);
    }

    private static void AddPlatform(Transform parent, string name, string spritePath, float x, float top)
    {
        Sprite sprite = LoadSprite(spritePath);
        if (!sprite)
        {
            Debug.LogWarning("[Level 1] Missing platform sprite: " + spritePath);
            return;
        }

        var platform = new GameObject(name);
        platform.transform.SetParent(parent, false);
        platform.transform.position = new Vector3(x, top - sprite.bounds.max.y, 0f);

        var renderer = platform.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 4;

        var topObject = new GameObject("Platform Top");
        topObject.transform.SetParent(platform.transform, false);
        topObject.layer = LayerMask.NameToLayer("Ground");
        var box = topObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(sprite.bounds.size.x * 0.9f, 0.3f);
        box.offset = new Vector2(0f, sprite.bounds.max.y - 0.15f);
    }

    private static void CreateCrate(Transform parent, string name, float x, float bottom)
    {
        Sprite sprite = LoadSprite("Assets/Environment/Props/Level 01/Market Crate.png");
        if (!sprite) return;

        var crate = new GameObject(name);
        crate.transform.SetParent(parent, false);
        crate.transform.position = new Vector3(x, bottom, 0f);
        crate.transform.localScale = Vector3.one * 1.3f;
        crate.layer = LayerMask.NameToLayer("Ground");

        var renderer = crate.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 5;

        var box = crate.AddComponent<BoxCollider2D>();
        box.size = sprite.bounds.size;
        box.offset = new Vector2(sprite.bounds.center.x, sprite.bounds.center.y);
    }

    private static void AddLantern(Transform parent, float x, float top)
    {
        Sprite arm = LoadSprite("Assets/Environment/Props/Level 01/18_lantern_arm.png");
        Sprite lantern = LoadSprite("Assets/Environment/Props/Level 07/Rooftop Lantern.png");
        if (!arm || !lantern) return;

        var armObject = new GameObject("Lantern Arm");
        armObject.transform.SetParent(parent, false);
        armObject.transform.position = new Vector3(x, top, 0f);
        var armRenderer = armObject.AddComponent<SpriteRenderer>();
        armRenderer.sprite = arm;
        armRenderer.sortingLayerName = "Ground";
        armRenderer.sortingOrder = 3;

        var lanternObject = new GameObject("Hanging Lantern");
        lanternObject.transform.SetParent(parent, false);
        lanternObject.transform.position = new Vector3(x, top - arm.bounds.max.y - lantern.bounds.max.y + 0.2f, 0f);
        var lanternRenderer = lanternObject.AddComponent<SpriteRenderer>();
        lanternRenderer.sprite = lantern;
        lanternRenderer.sortingLayerName = "Ground";
        lanternRenderer.sortingOrder = 3;
    }

    private static void BuildShop(Transform parent)
    {
        Sprite storeSprite = LoadSprite("Assets/Environment/Props/Level 01/Market Stall C.png");
        if (storeSprite)
        {
            var store = new GameObject("Shop Storefront");
            store.transform.SetParent(parent, false);
            store.transform.position = new Vector3(43.55f, -0.02f, 0f);
            store.transform.localScale = Vector3.one * 1.8f;
            store.layer = LayerMask.NameToLayer("Ground");
            var renderer = store.AddComponent<SpriteRenderer>();
            renderer.sprite = storeSprite;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 3;
        }

        Sprite exitSprite = LoadSprite("Assets/Environment/Props/Level 01/Market Exit Arch.png");
        if (exitSprite)
        {
            var exit = new GameObject("Market Exit Arch");
            exit.transform.SetParent(parent, false);
            exit.transform.position = new Vector3(47.35f, -0.03f, 0f);
            exit.transform.localScale = Vector3.one * 1.15f;
            var renderer = exit.AddComponent<SpriteRenderer>();
            renderer.sprite = exitSprite;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 4;
        }

    }

    private static void BuildFight(Transform parent)
    {
        CreatePoint(parent, "Thug Left Limit", 33.15f, 0f);
        CreatePoint(parent, "Thug Right Limit", 40.55f, 0f);

        Transform left = parent.Find("Thug Left Limit");
        Transform right = parent.Find("Thug Right Limit");

        var thugOne = CreateThug(parent, "Street Thug 1", 35.15f, -0.12f);
        var thugTwo = CreateThug(parent, "Street Thug 2", 38.35f, -0.12f);
        if (thugOne)
        {
            GuardLogic guard = thugOne.GetComponent<GuardLogic>();
            if (guard)
            {
                guard.leftLimit = left;
                guard.rightLimit = right;
            }
        }
        if (thugTwo)
        {
            GuardLogic guard = thugTwo.GetComponent<GuardLogic>();
            if (guard)
            {
                guard.leftLimit = left;
                guard.rightLimit = right;
            }
        }

        var keeper = new GameObject("Shopkeeper");
        keeper.transform.SetParent(parent, false);
        keeper.transform.position = new Vector3(42.35f, -0.02f, 0f);
        keeper.layer = LayerMask.NameToLayer("Default");
        var keeperRenderer = keeper.AddComponent<SpriteRenderer>();
        keeperRenderer.sprite = FindSprite(ShopkeeperSheet, "Frightened 01");
        keeperRenderer.sortingLayerName = "Player";
        keeperRenderer.sortingOrder = -2;
        keeperRenderer.flipX = true;
        keeper.AddComponent<FacePlayer>().spriteFacesRight = true;

        var keeperAnimator = keeper.AddComponent<Animator>();
        keeperAnimator.runtimeAnimatorController =
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ShopkeeperController);

        var keeperBox = keeper.AddComponent<BoxCollider2D>();
        keeperBox.size = new Vector2(0.64f, 1.6f);
        keeperBox.offset = new Vector2(0f, 0.87f);
        keeperBox.isTrigger = true;
    }

    private static GameObject CreateThug(Transform parent, string name, float x, float y)
    {
        Sprite idle = FindSprite("Assets/Characters/StreetThug/Animations/idle/e1-street-thug-idle.png", "e1-street-thug-idle_00");
        if (!idle) return null;

        var thug = new GameObject(name);
        thug.transform.SetParent(parent, false);
        thug.transform.position = new Vector3(x, y, 0f);

        var renderer = thug.AddComponent<SpriteRenderer>();
        renderer.sprite = idle;
        renderer.sortingLayerName = "Player";
        renderer.sortingOrder = -1;

        var animator = thug.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Characters/StreetThug/Animations/StreetThug_Level1.controller");

        var body = thug.AddComponent<Rigidbody2D>();
        body.gravityScale = 1f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var capsule = thug.AddComponent<CapsuleCollider2D>();
        capsule.direction = CapsuleDirection2D.Vertical;
        capsule.size = new Vector2(0.62f, 1.55f);
        capsule.offset = new Vector2(0f, 0.8f);

        var guard = thug.AddComponent<GuardLogic>();
        guard.isActive = false;
        guard.moveSpeed = 1.45f;
        guard.chaseRange = 7.5f;
        guard.attackRange = 1.25f;
        guard.attackCooldown = 1.6f;
        guard.strikeDuration = 0.55f;
        guard.spriteFacesRight = true;

        var health = thug.AddComponent<EnemyHealth>();
        health.maxHealth = 2;
        health.hurtRecoveryDuration = 0.6f;
        health.hideOnDeath = false;

        return thug;
    }

    private static void BuildManager(Transform parent)
    {
        var managerObject = new GameObject("Level1 Street Manager");
        managerObject.transform.SetParent(parent, false);
        var manager = managerObject.AddComponent<Level1StreetManager>();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player)
        {
            manager.player = player.transform;
            manager.controller = player.GetComponent<PlayerController>();
            manager.health = player.GetComponent<PlayerHealth>();
            manager.abilities = player.GetComponent<PlayerAbilities>();
            manager.animator = player.GetComponent<Animator>();
            manager.playerRenderer = player.GetComponent<SpriteRenderer>();

            RuntimeAnimatorController art = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Characters/EinabMan/Animation/EinabMan_Level1_Art.controller");
            if (manager.animator && art) manager.animator.runtimeAnimatorController = art;
            Sprite idle = FindSprite("Assets/Characters/EinabMan/Animation/Idle/Einab-Man-Idle.png", "Idle_0");
            if (manager.playerRenderer && idle) manager.playerRenderer.sprite = idle;
            player.transform.position = new Vector3(6f, -0.02f, 0f);
            if (manager.abilities) manager.abilities.hitDelay = 0.18f;
        }

        manager.hud = Object.FindObjectOfType<EinabMan.UI.EinabHud>();
        manager.dialogue = Object.FindObjectOfType<DialogueManager>();
        CameraFollow follow = Object.FindObjectOfType<CameraFollow>();
        manager.cameraFollow = follow;
        manager.audioManager = Object.FindObjectOfType<AudioManager>();

        GameObject ui = GameObject.Find("Level1 UI");
        if (ui)
        {
            Transform pause = ui.transform.Find("PauseCanvas/PausePanel");
            if (pause) manager.pausePanel = pause.gameObject;

            Transform transition = ui.transform.Find("TransitionCanvas");
            if (transition) manager.transitionPanel = transition.GetComponent<CanvasGroup>();

        }

        GameObject hintCanvas = GameObject.Find("HintCanvas");
        if (hintCanvas)
        {
            Transform hint = hintCanvas.transform.Find("HintPanel");
            if (hint)
            {
                manager.hintPanel = hint.gameObject;
                manager.hintText = hint.GetComponentInChildren<TMP_Text>(true);
            }
        }

        manager.punchClip = LoadClip("Assets/Audio/SFX/Level 01/Basic Punch.wav");
        manager.hitClip = LoadClip("Assets/Audio/SFX/Level 01/Hit.wav");
        manager.checkpointClip = LoadClip("Assets/Audio/SFX/Level 01/Checkpoint.wav");
        manager.victoryClip = LoadClip("Assets/Audio/SFX/Level 07/Victory.wav");
        manager.fallClip = LoadClip("Assets/Audio/SFX/Level 07/Einab Hurt.wav");
        manager.meowClip = LoadClip("Assets/Audio/SFX/Level 01/meow.mp3");

        var points = new GameObject("Checkpoints").transform;
        points.SetParent(parent, false);
        manager.startPoint = CreatePoint(points, "Start Point", 6f, -0.02f);
        manager.parkourPoint = CreatePoint(points, "Parkour Point", 11.15f, -0.02f);
        manager.fightPoint = CreatePoint(points, "Fight Point", 32.85f, -0.02f);

        manager.cat = Object.FindObjectOfType<MarketCat>();

        var thugObjects = new List<EnemyHealth>();
        GameObject one = GameObject.Find("Street Thug 1");
        GameObject two = GameObject.Find("Street Thug 2");
        if (one) thugObjects.Add(one.GetComponent<EnemyHealth>());
        if (two) thugObjects.Add(two.GetComponent<EnemyHealth>());
        manager.thugs = thugObjects.ToArray();

        GameObject keeper = GameObject.Find("Shopkeeper");
        manager.shopkeeper = keeper ? keeper.transform : null;
        if (keeper) manager.shopkeeperAnimator = keeper.GetComponent<Animator>();
    }

    private static void SetBarrierCollider()
    {
        GameObject barrier = GameObject.Find("Barrier");
        if (!barrier) return;

        barrier.layer = LayerMask.NameToLayer("Ground");
        var renderer = barrier.GetComponent<SpriteRenderer>();
        if (renderer)
        {
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 2;
        }

        BoxCollider2D box = barrier.GetComponent<BoxCollider2D>();
        if (!box) box = barrier.AddComponent<BoxCollider2D>();
        box.size = new Vector2(21.72f, 1.86f);
        box.offset = new Vector2(0f, 0.134f);
    }

    private static void ConfigureCat()
    {
        GameObject catObject = GameObject.Find("Market Cat");
        if (catObject)
        {
            SpriteRenderer renderer = catObject.GetComponent<SpriteRenderer>();
            if (renderer)
            {
                renderer.sortingLayerName = "Ground";
                renderer.sortingOrder = 6;
            }

            MarketCat cat = catObject.GetComponent<MarketCat>();
            if (!cat) cat = catObject.AddComponent<MarketCat>();
            cat.interactRange = 1.8f;
            cat.message = "meow";
            cat.meowClip = LoadClip("Assets/Audio/SFX/Level 01/meow.mp3");
            cat.barkColor = new Color(1f, 0.84f, 0.58f);
        }
    }

    private static void EnsureShopkeeperController()
    {
        Sprite[] idle = SheetSprites(ShopkeeperSheet, "Idle", 6);
        Sprite[] talk = SheetSprites(ShopkeeperSheet, "Talk", 6);
        Sprite[] frightened = SheetSprites(ShopkeeperSheet, "Frightened", 6);
        Sprite[] walk = SheetSprites(ShopkeeperSheet, "Walk", 8);
        if (idle[0] == null) return;

        AnimationClip idleClip = CreateClip("Assets/Characters/Level 01/Shopkeeper/Shopkeeper_Idle.anim", idle, 0.12f, true);
        AnimationClip talkClip = CreateClip("Assets/Characters/Level 01/Shopkeeper/Shopkeeper_Talk.anim", talk, 0.11f, true);
        AnimationClip frightenedClip = CreateClip("Assets/Characters/Level 01/Shopkeeper/Shopkeeper_Frightened.anim", frightened, 0.1f, true);
        AnimationClip walkClip = CreateClip("Assets/Characters/Level 01/Shopkeeper/Shopkeeper_Walk.anim", walk, 0.1f, true);

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ShopkeeperController))
            AssetDatabase.DeleteAsset(ShopkeeperController);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ShopkeeperController);
        controller.AddParameter("isTalking", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Frightened", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState idleState = machine.AddState("Idle");
        idleState.motion = idleClip;
        AnimatorState talkState = machine.AddState("Talk");
        talkState.motion = talkClip;
        AnimatorState frightenedState = machine.AddState("Frightened");
        frightenedState.motion = frightenedClip;
        AnimatorState walkState = machine.AddState("Walk");
        walkState.motion = walkClip;
        machine.defaultState = idleState;

        AnimatorStateTransition transition = idleState.AddTransition(talkState);
        transition.hasExitTime = false;
        transition.duration = 0.08f;
        transition.AddCondition(AnimatorConditionMode.If, 0f, "isTalking");

        transition = talkState.AddTransition(idleState);
        transition.hasExitTime = false;
        transition.duration = 0.08f;
        transition.AddCondition(AnimatorConditionMode.IfNot, 0f, "isTalking");

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    private static AnimationClip CreateClip(string path, Sprite[] frames, float frameDuration, bool loop)
    {
        if (!frames[0]) return null;

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }
        clip.ClearCurves();
        clip.frameRate = 60f;

        var binding = new EditorCurveBinding
        {
            path = string.Empty,
            type = typeof(SpriteRenderer),
            propertyName = "m_Sprite"
        };

        int extra = loop ? 1 : 0;
        var keys = new ObjectReferenceKeyframe[frames.Length + extra];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i * frameDuration, value = frames[i] };
        if (loop)
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length * frameDuration, value = frames[0] };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        settings.startTime = 0f;
        settings.stopTime = frames.Length * frameDuration;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static Transform CreatePoint(Transform parent, string name, float x, float y)
    {
        var point = new GameObject(name);
        point.transform.SetParent(parent, false);
        point.transform.position = new Vector3(x, y, 0f);
        return point.transform;
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>()) return;
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        eventSystem.transform.position = Vector3.zero;
    }

    private static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static AudioClip LoadClip(string path)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    private static Sprite FindSprite(string path, string name)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        foreach (Object asset in assets)
        {
            Sprite sprite = asset as Sprite;
            if (sprite && sprite.name == name) return sprite;
        }
        return null;
    }

    private static Sprite[] SheetSprites(string path, string prefix, int count)
    {
        var result = new Sprite[count];
        for (int i = 0; i < count; i++)
            result[i] = FindSprite(path, prefix + " " + (i + 1).ToString("00"));
        return result;
    }
}
