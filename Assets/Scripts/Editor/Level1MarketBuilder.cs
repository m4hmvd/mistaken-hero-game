#if UNITY_EDITOR
using System.Collections.Generic;
using EinabMan.Core;
using EinabMan.Items;
using EinabMan.Player;
using EinabMan.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Level1MarketBuilder
{
    private const string ScenePath = "Assets/Scenes/Level01.unity";

    [MenuItem("Tools/Einab/Build Level 1 Market")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Level1MarketBuilder] Exit Play Mode first.");
            return;
        }

        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            Debug.LogWarning("[Level1MarketBuilder] Open Level01 first.");
            return;
        }

        Apply();
    }

    private static void Apply()
    {
        try
        {
            Scene scene = SceneManager.GetActiveScene();
            Level1Manager manager = Object.FindObjectOfType<Level1Manager>(true);
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (!manager || !player)
            {
                Debug.LogError("[Level1MarketBuilder] Missing Level1Manager or Player.");
                return;
            }

            Transform gameplay = GameObject.Find("Gameplay")?.transform;
            Transform systems = GameObject.Find("Systems")?.transform;
            if (!gameplay) gameplay = manager.transform.parent;
            if (!systems) systems = gameplay;

            ConfigureSuitCase(manager);
            ConfigureLabBoard();
            GameObject cratePrefab = EnsureCratePrefab();
            GameObject thugTemplate = GameObject.Find("Street Thug 1");
            if (!thugTemplate) thugTemplate = GameObject.Find("Market Thug A");
            GameObject thugTwo = GameObject.Find("Street Thug 2");
            if (!thugTwo) thugTwo = GameObject.Find("Market Thug B");

            if (thugTemplate && !FindSceneObject("Market Thug A")) thugTemplate.name = "Market Thug A";
            if (thugTwo && !FindSceneObject("Market Thug B")) thugTwo.name = "Market Thug B";

            GameObject marketObject = FindSceneObject("Level1Market");
            if (!marketObject)
            {
                marketObject = new GameObject("Level1Market");
                marketObject.transform.SetParent(systems, false);
            }

            Level1Market market = marketObject.GetComponent<Level1Market>();
            if (!market) market = marketObject.AddComponent<Level1Market>();

            GameObject fruitSeller = BuildNpc("Vendor Fruit", "Assets/Characters/Level 05/Fruit Seller/Fruit Seller.png",
                "Assets/Characters/Level 05/Fruit Seller/Animations/Fruit Seller.controller",
                new Vector2(21.0f, -1.585f), new[] { "They took my best fruit!", "Please help us!" }, true,
                new Color(1f, 0.9f, 0.72f));

            GameObject cafeWaiter = BuildNpc("Vendor Cafe", "Assets/Characters/Level 05/Cafe Waiter/Cafe Waiter.png",
                "Assets/Characters/Level 05/Cafe Waiter/Animations/Cafe Waiter.controller",
                new Vector2(25.8f, -1.585f), new[] { "Not the cafe, please!", "I just cleaned the counter." }, false,
                new Color(1f, 0.9f, 0.72f));

            GameObject salma = BuildNpc("Vendor Salma", "Assets/Characters/Level 05/Salma/Salma.png",
                "Assets/Characters/Level 05/Salma/Animations/Salma.controller",
                new Vector2(29.6f, -1.585f), new[] { "They are taking everything!", "Asfour, be careful!" }, false,
                new Color(1f, 0.86f, 0.8f));

            BuildNpc("Market Bystander", "Assets/Characters/Level 05/Fruit Seller/Fruit Seller.png",
                "Assets/Characters/Level 05/Fruit Seller/Animations/Fruit Seller.controller",
                new Vector2(24.2f, -1.585f), new[] { "The thugs are everywhere!", "Einab Man is here!" }, false,
                new Color(1f, 0.95f, 0.85f));

            BuildNpc("Officer Taysir", "Assets/Characters/Level 05/Officer Taysir/Officer Taysir.png",
                "Assets/Characters/Level 05/Officer Taysir/Animations/Officer Taysir.controller",
                new Vector2(34.8f, -1.585f), new[] { "That brute is blocking the alley.", "Hit him when he winds up." }, true,
                new Color(0.78f, 0.9f, 1f));

            BuildNpc("Market Bystander 2", "Assets/Characters/Level 05/Cafe Waiter/Cafe Waiter.png",
                "Assets/Characters/Level 05/Cafe Waiter/Animations/Cafe Waiter.controller",
                new Vector2(45.4f, -1.585f), new[] { "He went that way!", "Stop him!" }, false,
                new Color(1f, 0.92f, 0.78f));

            BuildCat();

            GameObject guardA = EnsureGuard("Market Thug A", thugTemplate, gameplay, new Vector2(23.0f, -1.585f), true, true, cratePrefab);
            GameObject guardB = EnsureGuard("Market Thug B", GameObject.Find("Street Thug 2"), gameplay, new Vector2(27.8f, -1.585f), true, false, cratePrefab);
            GameObject guardC = EnsureGuard("Market Thug C", GameObject.Find("Market Thug A"), gameplay, new Vector2(31.2f, 1.25f), false, true, cratePrefab);

            MarketStall stallA = BuildStall("Market Stall A", "Assets/Environment/Props/Level 01/Market Stall A.png",
                new Vector2(21.6f, -1.55f), guardA, fruitSeller, "Bless you, Einab Man!");
            MarketStall stallB = BuildStall("Market Stall B", "Assets/Environment/Props/Level 01/Market Stall B.png",
                new Vector2(26.4f, -1.55f), guardB, cafeWaiter, "You saved my cafe!");
            MarketStall stallC = BuildStall("Market Stall C", "Assets/Environment/Props/Level 01/Market Stall C.png",
                new Vector2(30.2f, -1.55f), guardC, salma, "The market owes you one!");

            BuildPlatform("Market Awning Rooftop", new Vector2(33.6f, 0.85f));
            BuildCheckpoint("Checkpoint Beacon Boss", new Vector2(37.0f, -1.54f));

            GameObject boss = BuildBoss(gameplay);
            GameObject gate = BuildGate(gameplay);
            GameObject runner = BuildRunner(gameplay, thugTemplate, "Assets/UI/Sprites/Level 01/Punch Impact.png");

            DialogueLine[] shopkeeperLines =
            {
                new DialogueLine { speaker = "Shopkeeper", portrait = manager.shopkeeperPortrait, bubbleHeight = 2f, text = "My savings! You caught him. Thank you, Einab Man!" },
                new DialogueLine { speaker = "Einab Man", portrait = manager.einabPortrait, bubbleHeight = 1.5f, text = "The market is safe, hajj. Keep your money under the counter next time." }
            };

            market.manager = manager;
            market.health = player.GetComponent<PlayerHealth>();
            market.hud = Object.FindObjectOfType<EinabHud>(true);
            market.dialogue = Object.FindObjectOfType<DialogueManager>(true);
            market.stalls = new[] { stallA, stallB, stallC };
            market.miniBoss = boss ? boss.GetComponent<EnemyHealth>() : null;
            market.arenaGate = gate ? gate.GetComponent<Gate>() : null;
            market.runner = runner ? runner.GetComponent<RunnerThug>() : null;
            market.shopkeeper = manager.shopkeeper;
            market.shopkeeperLines = shopkeeperLines;
            market.stallClip = manager.checkpointClip;
            market.bossClip = manager.knockoutClip;
            market.chaseClip = manager.jumpClip;

            manager.market = market;
            manager.thugs = new EnemyHealth[0];
            manager.marketMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/Level 05/Market Streets.wav");
            if (manager.shopkeeperPrompt) manager.shopkeeperPrompt.SetActive(false);

            ConfigureCompletionCard(manager);
            ConfigureIntroText(manager);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Level1MarketBuilder] Level 1 market applied.");
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[Level1MarketBuilder] Failed: " + exception);
        }
    }

    private static void ConfigureSuitCase(Level1Manager manager)
    {
        GameObject suitCase = manager.suitCase ? manager.suitCase.gameObject : FindSceneObject("Prototype Suit Case");
        if (!suitCase) return;

        suitCase.transform.position = new Vector3(15.09f, -1.55f, 0f);
        SpriteRenderer renderer = suitCase.GetComponent<SpriteRenderer>();
        if (!renderer) renderer = suitCase.AddComponent<SpriteRenderer>();

        Sprite closed = LoadSprite("Assets/Environment/Props/Level 01/Suit Display.png");
        Sprite open = LoadSprite("Assets/Environment/Props/Level 01/Suit Display Open.png");
        renderer.sprite = closed;
        renderer.drawMode = SpriteDrawMode.Simple;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 5;

        Transform prompt = suitCase.transform.Find("Suit Prompt");
        if (prompt) prompt.localPosition = new Vector3(0f, 2.25f, 0f);

        manager.suitCase = suitCase.transform;
        manager.suitCaseRenderer = renderer;
        manager.openSuitCaseSprite = open;
    }

    private static void ConfigureLabBoard()
    {
        GameObject board = FindSceneObject("Formula Chalkboard");
        if (!board) return;

        board.transform.position = new Vector3(7.82f, 2.14f, 0f);
        board.transform.localScale = Vector3.one * 1.2f;

        SpriteRenderer renderer = board.GetComponent<SpriteRenderer>();
        if (!renderer) renderer = board.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("Assets/Environment/Props/Level 01/Lab Formula Board.png");
        renderer.drawMode = SpriteDrawMode.Simple;
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 4;
    }

    private static GameObject EnsureCratePrefab()
    {
        const string folder = "Assets/Prefabs/Items";
        const string path = folder + "/Thrown Crate.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing) return existing;

        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Items");

        GameObject root = new GameObject("Thrown Crate");
        SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("Assets/Environment/Props/Level 01/Market Crate.png");
        renderer.sortingLayerName = "Player";
        renderer.sortingOrder = 10;
        root.transform.localScale = Vector3.one * 0.5f;

        Rigidbody2D body = root.AddComponent<Rigidbody2D>();
        body.gravityScale = 2.2f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        BoxCollider2D box = root.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1.2f, 1.2f);

        EnemyHealth health = root.AddComponent<EnemyHealth>();
        health.maxHealth = 1;
        health.hurtRecoveryDuration = 0f;
        health.healthBarCanvas = null;
        health.healthBarFill = null;

        root.AddComponent<CrateProjectile>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    private static GameObject EnsureGuard(string name, GameObject template, Transform parent, Vector2 position, bool mobile, bool thrower, GameObject cratePrefab)
    {
        GameObject guard = FindSceneObject(name);
        if (!guard && template)
        {
            guard = Object.Instantiate(template, parent);
            guard.name = name;
        }

        if (!guard) return null;

        guard.transform.position = new Vector3(position.x, position.y, 0f);
        guard.transform.localScale = Vector3.one;

        SpriteRenderer renderer = guard.GetComponent<SpriteRenderer>();
        if (renderer)
        {
            renderer.sortingLayerName = "Player";
            renderer.sortingOrder = 1;
        }

        GuardLogic guardLogic = guard.GetComponent<GuardLogic>();
        Rigidbody2D body = guard.GetComponent<Rigidbody2D>();
        EnemyHealth health = guard.GetComponent<EnemyHealth>();

        if (health)
        {
            health.maxHealth = name == "Market Thug B" ? 3 : 2;
            health.hurtRecoveryDuration = 0.3f;
        }

        if (mobile)
        {
            if (guardLogic)
            {
                guardLogic.isActive = false;
                guardLogic.leftLimit = null;
                guardLogic.rightLimit = null;
                guardLogic.moveSpeed = 1.45f;
                guardLogic.chaseRange = 5.5f;
                guardLogic.attackRange = 1.2f;
                guardLogic.attackCooldown = 1.4f;
                guardLogic.strikeDuration = 0.65f;
                guardLogic.spriteFacesRight = true;
                guardLogic.healthBarCanvas = null;
            }
        }
        else
        {
            if (guardLogic)
            {
                guardLogic.isActive = false;
                guardLogic.leftLimit = null;
                guardLogic.rightLimit = null;
                guardLogic.spriteFacesRight = true;
                guardLogic.healthBarCanvas = null;
            }
            if (body)
            {
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0f;
                body.constraints = RigidbodyConstraints2D.FreezeAll;
            }
            if (renderer) renderer.flipX = true;
        }

        CrateThrower throwerComponent = guard.GetComponent<CrateThrower>();
        if (thrower)
        {
            if (!throwerComponent) throwerComponent = guard.AddComponent<CrateThrower>();
            Transform origin = guard.transform.Find("Throw Origin");
            if (!origin)
            {
                GameObject originObject = new GameObject("Throw Origin");
                originObject.transform.SetParent(guard.transform, false);
                origin = originObject.transform;
            }
            origin.localPosition = new Vector3(0f, 1.2f, 0f);

            throwerComponent.cratePrefab = cratePrefab;
            throwerComponent.throwOrigin = origin;
            throwerComponent.range = 8.5f;
            throwerComponent.cooldown = 2.4f;
            throwerComponent.throwSpeed = 5.2f;
            throwerComponent.upwardSpeed = 4.4f;
            throwerComponent.maxThrows = mobile ? 2 : 4;
            throwerComponent.active = false;
        }
        else if (throwerComponent)
        {
            Object.DestroyImmediate(throwerComponent);
        }

        return guard;
    }

    private static MarketStall BuildStall(string name, string spritePath, Vector2 position, GameObject guard, GameObject vendor, string bark)
    {
        GameObject stall = FindSceneObject(name);
        if (!stall)
        {
            stall = new GameObject(name);
            stall.transform.SetParent(GameObject.Find("Gameplay")?.transform, false);
        }

        stall.transform.position = new Vector3(position.x, position.y, 0f);
        SpriteRenderer renderer = stall.GetComponent<SpriteRenderer>();
        if (!renderer) renderer = stall.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite(spritePath);
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 2;

        MarketStall component = stall.GetComponent<MarketStall>();
        if (!component) component = stall.AddComponent<MarketStall>();
        component.stallName = name;
        component.guard = guard ? guard.GetComponent<EnemyHealth>() : null;
        component.vendor = vendor ? vendor.transform : null;
        component.rescueBark = bark;
        return component;
    }

    private static GameObject BuildNpc(string name, string sheetPath, string controllerPath, Vector2 position, string[] lines, bool oneShot, Color color)
    {
        GameObject npc = FindSceneObject(name);
        if (!npc)
        {
            npc = new GameObject(name);
            npc.transform.SetParent(GameObject.Find("Gameplay")?.transform, false);
        }

        npc.transform.position = new Vector3(position.x, position.y, 0f);
        npc.transform.localScale = Vector3.one;

        SpriteRenderer renderer = npc.GetComponent<SpriteRenderer>();
        if (!renderer) renderer = npc.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadIdleSprite(sheetPath);
        renderer.sortingLayerName = "Player";
        renderer.sortingOrder = 0;

        Animator animator = npc.GetComponent<Animator>();
        if (!animator) animator = npc.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(controllerPath);
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        MarketNpc npcComponent = npc.GetComponent<MarketNpc>();
        if (!npcComponent) npcComponent = npc.AddComponent<MarketNpc>();
        npcComponent.lines = lines;
        npcComponent.oneShot = oneShot;
        npcComponent.barkColor = color;
        npcComponent.triggerRadius = 4.2f;
        npcComponent.cooldown = 16f;
        return npc;
    }

    private static void BuildCat()
    {
        GameObject cat = FindSceneObject("Market Cat");
        if (!cat)
        {
            cat = new GameObject("Market Cat");
            cat.transform.SetParent(GameObject.Find("Gameplay")?.transform, false);
        }

        cat.transform.position = new Vector3(25.2f, -1.55f, 0f);
        SpriteRenderer renderer = cat.GetComponent<SpriteRenderer>();
        if (!renderer) renderer = cat.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("Assets/Environment/Props/Level 01/Market Cat.png");
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 7;

        MarketNpc npc = cat.GetComponent<MarketNpc>();
        if (!npc) npc = cat.AddComponent<MarketNpc>();
        npc.lines = new[] { "Meow.", "Mrrp." };
        npc.oneShot = true;
        npc.triggerRadius = 2.6f;
        npc.cooldown = 30f;
        npc.barkColor = new Color(1f, 0.78f, 0.5f);
    }

    private static void BuildPlatform(string name, Vector2 position)
    {
        GameObject template = GameObject.Find("Market Awning Platform");
        GameObject platform = FindSceneObject(name);
        if (!platform && template)
        {
            platform = Object.Instantiate(template, template.transform.parent);
            platform.name = name;
        }
        if (!platform) return;

        platform.transform.position = new Vector3(position.x, position.y, 0f);
        platform.transform.localScale = Vector3.one;
        SpriteRenderer renderer = platform.GetComponent<SpriteRenderer>();
        if (renderer)
        {
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 5;
        }
    }

    private static void BuildCheckpoint(string name, Vector2 position)
    {
        GameObject template = GameObject.Find("Checkpoint Beacon");
        GameObject checkpoint = FindSceneObject(name);
        if (!checkpoint && template)
        {
            checkpoint = Object.Instantiate(template, template.transform.parent);
            checkpoint.name = name;
        }
        if (!checkpoint) return;

        checkpoint.transform.position = new Vector3(position.x, position.y, 0f);
    }

    private static GameObject BuildBoss(Transform parent)
    {
        GameObject boss = FindSceneObject("Brute Guard Boss");
        if (!boss)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Brute Guard.prefab");
            if (!prefab) return null;
            boss = Object.Instantiate(prefab, parent);
            boss.name = "Brute Guard Boss";
        }

        boss.transform.position = new Vector3(39.2f, -1.7f, 0f);
        boss.transform.localScale = Vector3.one;

        SpriteRenderer renderer = boss.GetComponent<SpriteRenderer>();
        if (renderer)
        {
            renderer.sortingLayerName = "Player";
            renderer.sortingOrder = 1;
        }

        EnemyHealth health = boss.GetComponent<EnemyHealth>();
        if (health)
        {
            health.maxHealth = 7;
            health.hurtRecoveryDuration = 0.35f;
        }

        GuardLogic guard = boss.GetComponent<GuardLogic>();
        if (guard)
        {
            guard.isActive = false;
            guard.moveSpeed = 1.0f;
            guard.chaseRange = 7f;
            guard.attackRange = 1.35f;
            guard.attackCooldown = 1.6f;
            guard.strikeDuration = 0.7f;
            guard.spriteFacesRight = true;
            guard.leftLimit = null;
            guard.rightLimit = null;
            Transform bar = boss.transform.Find("HealthBarCanvas");
            if (bar) guard.healthBarCanvas = bar.gameObject;
        }

        return boss;
    }

    private static GameObject BuildGate(Transform parent)
    {
        GameObject gate = FindSceneObject("Market Gate");
        if (!gate)
        {
            gate = new GameObject("Market Gate");
            gate.transform.SetParent(parent, false);
        }

        gate.transform.position = new Vector3(42f, -1.55f, 0f);
        gate.transform.localScale = new Vector3(0.7f, 0.7f, 1f);

        SpriteRenderer renderer = gate.GetComponent<SpriteRenderer>();
        if (!renderer) renderer = gate.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite("Assets/Environment/Props/Level 03/Shop Shutter Closed.png");
        renderer.sortingLayerName = "Ground";
        renderer.sortingOrder = 10;

        BoxCollider2D collider = gate.GetComponent<BoxCollider2D>();
        if (!collider) collider = gate.AddComponent<BoxCollider2D>();
        collider.offset = new Vector2(0f, 2.5f);
        collider.size = new Vector2(2.6f, 7f);

        Gate gateComponent = gate.GetComponent<Gate>();
        if (!gateComponent) gateComponent = gate.AddComponent<Gate>();
        gateComponent.openHeight = 3.2f;
        gateComponent.openSpeed = 4f;

        return gate;
    }

    private static GameObject BuildRunner(Transform parent, GameObject template, string impactPath)
    {
        GameObject runner = FindSceneObject("Market Runner");
        if (!runner && template)
        {
            runner = Object.Instantiate(template, parent);
            runner.name = "Market Runner";
        }
        if (!runner) return null;

        runner.transform.position = new Vector3(43.2f, -1.585f, 0f);
        runner.transform.localScale = Vector3.one;

        SpriteRenderer renderer = runner.GetComponent<SpriteRenderer>();
        if (renderer)
        {
            renderer.sortingLayerName = "Player";
            renderer.sortingOrder = 1;
        }

        EnemyHealth health = runner.GetComponent<EnemyHealth>();
        if (health)
        {
            health.maxHealth = 2;
            health.hurtRecoveryDuration = 0.25f;
        }

        GuardLogic guard = runner.GetComponent<GuardLogic>();
        if (guard)
        {
            guard.isActive = false;
            guard.leftLimit = null;
            guard.rightLimit = null;
            guard.moveSpeed = 1.4f;
            guard.chaseRange = 5f;
            guard.spriteFacesRight = true;
            guard.healthBarCanvas = null;
        }

        RunnerThug runnerComponent = runner.GetComponent<RunnerThug>();
        if (!runnerComponent) runnerComponent = runner.AddComponent<RunnerThug>();
        runnerComponent.runSpeed = 4.1f;
        runnerComponent.stopX = 54.2f;

        CrateThrower runnerThrower = runner.GetComponent<CrateThrower>();
        if (runnerThrower) Object.DestroyImmediate(runnerThrower);

        Transform loot = runner.transform.Find("Stolen Cash Box");
        if (!loot)
        {
            GameObject lootObject = new GameObject("Stolen Cash Box");
            lootObject.transform.SetParent(runner.transform, false);
            SpriteRenderer lootRenderer = lootObject.AddComponent<SpriteRenderer>();
            lootRenderer.sprite = LoadSprite("Assets/Environment/Props/Level 01/Prototype Suit Case.png");
            lootRenderer.sortingLayerName = "Player";
            lootRenderer.sortingOrder = 4;
            lootObject.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            lootObject.transform.localScale = Vector3.one * 0.55f;
            loot = lootObject.transform;
        }

        runnerComponent.carriedLoot = loot.gameObject;
        runner.SetActive(false);
        return runner;
    }

    private static void ConfigureCompletionCard(Level1Manager manager)
    {
        GameObject canvas = GameObject.Find("CompleteCanvas");
        if (!canvas) return;

        Transform panel = FindDeep(canvas.transform, "CompletePanel");
        Transform card = FindDeep(panel, "Complete Card");
        if (!card) return;

        Transform stats = FindDeep(card, "Stats");
        if (stats)
        {
            RectTransform rect = stats.GetComponent<RectTransform>();
            if (rect)
            {
                rect.anchorMin = new Vector2(0.5f, 0.43f);
                rect.anchorMax = new Vector2(0.5f, 0.43f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(680f, 150f);
            }

            TMP_Text text = stats.GetComponent<TMP_Text>();
            if (text)
            {
                text.fontSize = 30f;
                text.lineSpacing = 1.05f;
                text.alignment = TextAlignmentOptions.Center;
            }
        }

        Transform subtitle = FindDeep(card, "Subtitle");
        if (subtitle)
        {
            TMP_Text text = subtitle.GetComponent<TMP_Text>();
            if (text) text.text = "The market is safe. The neighborhood has its hero.";
        }
    }

    private static void ConfigureIntroText(Level1Manager manager)
    {
        if (!manager) return;
        // The intro lines are built in Level1Manager.IntroSequence.
    }

    private static GameObject FindSceneObject(string name)
    {
        foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (candidate.scene == SceneManager.GetActiveScene() && candidate.name == name)
                return candidate;
        }
        return null;
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (!root) return null;
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
    }

    private static Sprite LoadSprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite) return sprite;

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite candidate) return candidate;
        return null;
    }

    private static Sprite LoadIdleSprite(string path)
    {
        Sprite fallback = null;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (!(asset is Sprite sprite)) continue;
            if (!fallback) fallback = sprite;
            string lower = sprite.name.ToLowerInvariant();
            if (lower.Contains("idle") && (lower.EndsWith("_0") || lower.Contains("idle_0") || lower.Contains(" idl")))
                return sprite;
        }

        if (fallback) return fallback;

        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
            if (asset is Sprite sprite) return sprite;
        return null;
    }
}
#endif
