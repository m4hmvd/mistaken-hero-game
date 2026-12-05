#if UNITY_EDITOR
using EinabMan.Core;
using EinabMan.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public static class Level01Fix
{
    private const string ScenePath = "Assets/Scenes/Level01.unity";

    [MenuItem("Tools/Einab/Fix Level 01 Sorting and HUD")]
    public static void FixMenu()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
        {
            Debug.LogWarning("[Level01Fix] Open Level01 before running the fix.");
            return;
        }

        ApplyFix();
    }

    private static bool ApplyFix()
    {
        try
        {
            Scene scene = SceneManager.GetActiveScene();
            FixSorting(scene);
            FixGroundTilemap(scene);
            FixPit(scene);
            FixHud(scene);
            FixManagerDeck(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Level01Fix] Sorting, ground tilemap and HUD fixes applied.");
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("[Level01Fix] Fix failed: " + exception);
            return false;
        }
    }

    private static void FixSorting(Scene scene)
    {
        foreach (SpriteRenderer renderer in Object.FindObjectsOfType<SpriteRenderer>(true))
        {
            if (renderer.gameObject.scene != scene) continue;

            string name = renderer.gameObject.name;
            if (name == "Lab Background" || name == "Street Background")
                SetSorting(renderer, "Default", 0);
            else if (name == "Pit")
                SetSorting(renderer, "Ground", 1);
            else if (name == "Produce Cart")
                SetSorting(renderer, "Player", 1);
            else if (name == "Player")
                SetSorting(renderer, "Player", 2);
            else if (name == "Suit Prompt" || name == "Shopkeeper Prompt")
                SetSorting(renderer, "Player", 5);
            else if (IsCharacter(name))
                SetSorting(renderer, "Player", 0);
            else if (name == "Lab Sliding Shutter" || name == "Market Exit Arch")
                SetSorting(renderer, "Ground", 10);
            else if (name == "Shop Awning")
                SetSorting(renderer, "Ground", 6);
            else if (name == "Training Deck" || name == "Market Awning Platform" ||
                     name == "Carved Balcony Platform" || name.StartsWith("Market Crate"))
                SetSorting(renderer, "Ground", 5);
            else
                SetSorting(renderer, "Ground", 4);
        }

        foreach (TilemapRenderer renderer in Object.FindObjectsOfType<TilemapRenderer>(true))
        {
            if (renderer.gameObject.scene != scene) continue;
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 0;
        }
    }

    private static bool IsCharacter(string name)
    {
        return name == "Dr. Bayram" || name == "Shafiqa" || name == "Shopkeeper" ||
               name == "Street Thug 1" || name == "Street Thug 2" ||
               name == "Training Dummy" || name == "Prototype Suit Case" ||
               name == "Checkpoint Beacon" || name == "Optional Jujube Bunch";
    }

    private static void SetSorting(SpriteRenderer renderer, string layer, int order)
    {
        renderer.sortingLayerName = layer;
        renderer.sortingOrder = order;
    }

    private static void FixGroundTilemap(Scene scene)
    {
        Tilemap tilemap = null;
        foreach (Tilemap candidate in Object.FindObjectsOfType<Tilemap>(true))
        {
            if (candidate.gameObject.scene != scene) continue;
            tilemap = candidate;
            break;
        }

        if (!tilemap)
        {
            Debug.LogError("[Level01Fix] No Tilemap found in Level01. Add a Grid and Tilemap first.");
            return;
        }

        Grid grid = tilemap.GetComponentInParent<Grid>();
        if (grid)
        {
            grid.transform.position = Vector3.zero;
            grid.transform.rotation = Quaternion.identity;
            grid.transform.localScale = Vector3.one;
            grid.gameObject.layer = LayerMask.NameToLayer("Ground");
        }

        tilemap.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        tilemap.transform.localRotation = Quaternion.identity;
        tilemap.transform.localScale = Vector3.one;
        tilemap.gameObject.layer = LayerMask.NameToLayer("Ground");
        tilemap.ClearAllTiles();

        Tile curbLeft = LoadTile("Curb Left");
        Tile pavingA = LoadTile("Paving A");
        Tile pavingB = LoadTile("Paving B");
        Tile curbRight = LoadTile("Curb Right");

        if (!curbLeft || !pavingA || !pavingB || !curbRight)
        {
            Debug.LogError("[Level01Fix] Missing Level 1 ground tiles.");
            return;
        }

        PaintSegment(tilemap, 0, 17, curbLeft, pavingA, pavingB, curbRight);
        PaintSegment(tilemap, 18, 32, curbLeft, pavingA, pavingB, curbRight);
        PaintSegment(tilemap, 35, 57, curbLeft, pavingA, pavingB, curbRight);

        TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
        if (renderer)
        {
            renderer.sortingLayerName = "Ground";
            renderer.sortingOrder = 0;
        }

        Rigidbody2D body = tilemap.GetComponent<Rigidbody2D>();
        if (!body) body = tilemap.gameObject.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        body.simulated = true;
        body.gravityScale = 0f;

        CompositeCollider2D composite = tilemap.GetComponent<CompositeCollider2D>();
        if (!composite) composite = tilemap.gameObject.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;

        TilemapCollider2D tilemapCollider = tilemap.GetComponent<TilemapCollider2D>();
        if (!tilemapCollider) tilemapCollider = tilemap.gameObject.AddComponent<TilemapCollider2D>();
        tilemapCollider.usedByComposite = true;

        composite.GenerateGeometry();

        EnsureLabGroundFallback(scene);
        Debug.Log("[Level01Fix] Ground tilemap painted: lab 0-17, street 18-32 and 35-57, pit 33-34.");
    }

    private static void PaintSegment(Tilemap tilemap, int minX, int maxX, Tile curbLeft,
        Tile pavingA, Tile pavingB, Tile curbRight)
    {
        for (int x = minX; x <= maxX; x++)
        {
            Tile surface = x == minX ? curbLeft : x == maxX ? curbRight :
                ((x - minX) % 2 == 0 ? pavingA : pavingB);
            Tile fill = (x - minX) % 2 == 0 ? pavingA : pavingB;

            tilemap.SetTile(new Vector3Int(x, -3, 0), surface);
            tilemap.SetTile(new Vector3Int(x, -4, 0), fill);
        }
    }

    private static Tile LoadTile(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Tile>(
            "Assets/Environment/Tilesets/Level 1 Lab and Street/Tiles/" + name + ".asset");
    }

    private static void EnsureLabGroundFallback(Scene scene)
    {
        if (GameObject.Find("Lab Ground")) return;

        GameObject fallback = new GameObject("Lab Ground");
        fallback.layer = LayerMask.NameToLayer("Ground");
        fallback.transform.position = new Vector3(9.1f, -2.05f, 0f);

        Transform world = GameObject.Find("World")?.transform;
        if (world) fallback.transform.SetParent(world, false);

        BoxCollider2D box = fallback.AddComponent<BoxCollider2D>();
        box.size = new Vector2(18.2f, 1f);
    }

    private static void FixPit(Scene scene)
    {
        GameObject pit = GameObject.Find("Pit");
        if (pit && pit.scene == scene)
        {
            pit.transform.position = new Vector3(34f, -2.05f, 0f);
            pit.transform.localScale = new Vector3(2f, 1f, 1f);

            SpriteRenderer renderer = pit.GetComponent<SpriteRenderer>();
            if (renderer) SetSorting(renderer, "Ground", 1);
        }

        GameObject drop = GameObject.Find("Deadly Drop");
        if (drop && drop.scene == scene)
        {
            drop.transform.position = new Vector3(34f, -4f, 0f);
            BoxCollider2D box = drop.GetComponent<BoxCollider2D>();
            if (box) box.size = new Vector2(2f, 2f);
        }
    }

    private static void FixManagerDeck(Scene scene)
    {
        Level1Manager manager = Object.FindObjectOfType<Level1Manager>();
        if (!manager) return;

        GameObject deck = GameObject.Find("Training Deck");
        if (!deck || deck.scene != scene) return;

        BoxCollider2D box = deck.GetComponent<BoxCollider2D>();
        if (!box) return;

        Bounds bounds = box.bounds;
        manager.trainingDeck = deck.transform;
        manager.deckTop = bounds.max.y;
        manager.deckLeft = bounds.min.x;
        manager.deckRight = bounds.max.x;
    }

    private static void FixHud(Scene scene)
    {
        EinabHud hud = Object.FindObjectOfType<EinabHud>(true);
        if (!hud || hud.gameObject.scene != scene) return;

        Canvas hudCanvas = hud.GetComponent<Canvas>();
        if (hudCanvas) hudCanvas.sortingOrder = 10;

        Transform abilities = FindDeep(hud.transform, "Abilities");
        if (abilities)
        {
            RectTransform rect = abilities.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(-254f, 108f);
            rect.sizeDelta = new Vector2(222f, 82f);
        }

        Hide(hud.transform, "Air Dash slot");
        Hide(hud.transform, "Super Punch slot");
        Hide(hud.transform, "Boss");

        Transform goal = FindDeep(hud.transform, "Goal");
        if (goal)
        {
            RectTransform rect = goal.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(19.75f, -34f);
            rect.sizeDelta = new Vector2(336.5f, 46f);

            Text label = goal.GetComponent<Text>();
            if (label)
            {
                label.resizeTextMinSize = 14;
                label.resizeTextMaxSize = 26;
            }
        }

        SetCanvasOrder(scene, "DialogueCanvas", 20);
        SetCanvasOrder(scene, "CompleteCanvas", 30);
        SetCanvasOrder(scene, "PauseCanvas", 40);
    }

    private static void SetCanvasOrder(Scene scene, string name, int order)
    {
        GameObject found = GameObject.Find(name);
        if (!found || found.scene != scene) return;
        Canvas canvas = found.GetComponent<Canvas>();
        if (canvas) canvas.sortingOrder = order;
    }

    private static void Hide(Transform root, string name)
    {
        Transform found = FindDeep(root, name);
        if (found) found.gameObject.SetActive(false);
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
}
#endif
