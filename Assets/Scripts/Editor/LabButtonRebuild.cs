#if UNITY_EDITOR
using System.IO;
using System.Linq;
using EinabMan.Items;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only tool: makes a clean copy of the lab button picture sheet and rebuilds the button's animation from it. It never runs in the game.
public static class LabButtonRebuild
{
    // The original sheet and the clean copy.
    private const string OldSheet = "Assets/Environment/Props/Level 01/einab_lab_button_animation_spritesheet_transparent.png";
    private const string NewSheet = "Assets/Environment/Props/Level 01/einab_lab_button_rig.png";

    // Copies the sheet, slices it into 6 frames, rebuilds the button animator and saves the scene.
    public static void Rebuild()
    {
        if (File.Exists(NewSheet + ".meta")) File.Delete(NewSheet + ".meta");
        if (!File.Exists(NewSheet)) File.Copy(OldSheet, NewSheet, false);
        AssetDatabase.ImportAsset(NewSheet, ImportAssetOptions.ForceUpdate);

        Sprite[] frames = Level1MockupBuilder.RebuildButtonSheet(NewSheet);
        if (frames == null || frames.Length != 6 || frames.Any(s => !s))
        {
            Debug.LogError("[LabButtonRebuild] Button sheet did not produce 6 valid sprites.");
            return;
        }

        GameObject button = GameObject.Find("Lab Door Button");
        if (!button)
        {
            Debug.LogError("[LabButtonRebuild] Lab Door Button not found.");
            return;
        }

        LabPropAnimatorBuilder.RebuildButtonOnly(button, frames);
        LabDoorButton script = button.GetComponent<LabDoorButton>();
        if (script)
        {
            script.frames = frames;
            script.spriteRenderer = button.GetComponent<SpriteRenderer>();
            EditorUtility.SetDirty(script);
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[LabButtonRebuild] Button rebuilt with a clean sheet. Door and suit untouched.");
    }
}
#endif
