#if UNITY_EDITOR
using System.IO;
using System.Linq;
using EinabMan.Items;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only tool (Tools > Einab menu): restores the lab door hitbox and the button's drawing order, and rebuilds the button frames. It never runs in the game.
public static class LabEditRestore
{
    // The button picture sheet.
    private const string ButtonSheet = "Assets/Environment/Props/Level 01/einab_lab_button_animation_spritesheet_transparent.png";

    [MenuItem("Tools/Einab/Fix Lab Button And Restore Edits", false, -1000)]
    // Fixes the door hitbox size, the button's layer and frames, then saves the scene.
    public static void FixButtonAndRestoreEdits()
    {
        GameObject door = GameObject.Find("Lab Sliding Shutter");
        if (door)
        {
            BoxCollider2D box = door.GetComponent<BoxCollider2D>();
            if (box)
            {
                box.size = new Vector2(1.3881415f, 2.1017838f);
                box.offset = new Vector2(0f, 1.0508919f);
                EditorUtility.SetDirty(box);
            }
        }

        GameObject button = GameObject.Find("Lab Door Button");
        if (button)
        {
            SpriteRenderer renderer = button.GetComponent<SpriteRenderer>();
            if (renderer)
            {
                renderer.sortingLayerName = "Ground";
                renderer.sortingOrder = 12;
                EditorUtility.SetDirty(renderer);
            }

            if (File.Exists(ButtonSheet + ".meta")) File.Delete(ButtonSheet + ".meta");
            AssetDatabase.ImportAsset(ButtonSheet, ImportAssetOptions.ForceUpdate);
            Sprite[] frames = Level1MockupBuilder.RebuildButtonSheet();
            if (frames != null && frames.Length > 0)
            {
                LabPropAnimatorBuilder.RebuildButtonOnly(button, frames);
                LabDoorButton script = button.GetComponent<LabDoorButton>();
                if (script)
                {
                    script.frames = frames;
                    EditorUtility.SetDirty(script);
                }
            }
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[LabEditRestore] Button visible and static until E. Door collider and button sorting restored.");
    }
}
#endif
