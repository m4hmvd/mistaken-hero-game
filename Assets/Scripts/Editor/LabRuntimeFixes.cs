#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only tool (Tools > Einab menu): fixes the lab floor hitboxes and stops the button sliding when pressed. It never runs in the game.
public static class LabRuntimeFixes
{
    // The button picture sheet whose pivots it fixes.
    private const string ButtonRigMeta =
        "Assets/Environment/Props/Level 01/einab_lab_button_rig.png";

    [MenuItem("Tools/Einab/Fix Lab Falling And Button Shift", false, -1000)]
    // Runs all the fixes, then saves the scene.
    public static void Apply()
    {
        FixGround("Lab Ground Left", 1.5f, 5f);
        FixGround("Lab Ground Right", 20.6f, 29.2f);
        FixButtonPressPivots();
        FixButtonPressPosition();

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[LabRuntimeFixes] Ground colliders and button press pivots fixed.");
    }

    // Moves a floor piece and sizes its hitbox so the player cannot fall through.
    private static void FixGround(string name, float centerX, float width)
    {
        GameObject ground = GameObject.Find(name);
        if (!ground) return;
        ground.transform.position = new Vector3(centerX, -0.5f, 0f);
        BoxCollider2D box = ground.GetComponent<BoxCollider2D>();
        if (!box) return;
        box.size = new Vector2(width, 1f);
        box.offset = Vector2.zero;
        EditorUtility.SetDirty(box);
    }

    // Sets the button's position keys in its press animation.
    private static void FixButtonPressPosition()
    {
        const string clipPath = "Assets/Environment/Props/Level 01/Animations/Lab Button Press.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (!clip) return;

        EditorCurveBinding binding = EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.x");
        Keyframe[] keys =
        {
            new Keyframe(0f, 33.6947f),
            new Keyframe(0.125f, 33.7634f),
            new Keyframe(0.25f, 33.8291f)
        };
        AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(keys));
        EditorUtility.SetDirty(clip);

        GameObject button = GameObject.Find("Lab Door Button");
        Animator animator = button ? button.GetComponent<Animator>() : null;
        if (animator)
        {
            animator.applyRootMotion = true;
            EditorUtility.SetDirty(animator);
        }
    }

    // Moves the pivot of the 3 press frames so the button stays in place.
    private static void FixButtonPressPivots()
    {
        TextureImporter importer = AssetImporter.GetAtPath(ButtonRigMeta) as TextureImporter;
        if (!importer) return;
        SpriteMetaData[] metas = importer.spritesheet;
        if (metas == null || metas.Length < 6) return;

        // Keep the idle frame where the button was placed. Align the three press
        // frames to the idle red-dome position so the button does not slide left.
        metas[3].alignment = (int)SpriteAlignment.Custom;
        metas[3].pivot = new Vector2(0.5029297f, 0f);
        metas[4].alignment = (int)SpriteAlignment.Custom;
        metas[4].pivot = new Vector2(0.4541016f, 0f);
        metas[5].alignment = (int)SpriteAlignment.Custom;
        metas[5].pivot = new Vector2(0.4130859f, 0f);

        importer.spritesheet = metas;
        importer.SaveAndReimport();
    }
}
#endif
