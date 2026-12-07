#if UNITY_EDITOR
using System.Linq;
using EinabMan.Items;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only tool (Tools > Einab menu): rebuilds the lab button and door animations so they play in place. It never runs in the game.
public static class LabAlignAnimations
{
    // The two picture sheets it works on.
    private const string ButtonSheet = "Assets/Environment/Props/Level 01/einab_lab_button_aligned.png";
    private const string DoorSheet = "Assets/Environment/Props/Level 01/Pixel-Art Teal Door Aligned.png";

    [MenuItem("Tools/Einab/Align Lab Button And Door Animations", false, -1000)]
    // Rebuilds the button frames and animator, then the door frames and animator, then saves the scene.
    public static void Apply()
    {
        Sprite[] buttonFrames = Level1MockupBuilder.RebuildButtonSheet(ButtonSheet);
        if (buttonFrames != null && buttonFrames.Length == 6 && buttonFrames.All(s => s))
        {
            GameObject button = GameObject.Find("Lab Door Button");
            if (button)
            {
                LabPropAnimatorBuilder.RebuildButtonOnly(button, buttonFrames);
                LabDoorButton script = button.GetComponent<LabDoorButton>();
                if (script)
                {
                    script.frames = buttonFrames;
                    script.spriteRenderer = button.GetComponent<SpriteRenderer>();
                    EditorUtility.SetDirty(script);
                }
                Animator animator = button.GetComponent<Animator>();
                if (animator)
                {
                    animator.applyRootMotion = false;
                    EditorUtility.SetDirty(animator);
                }
            }
        }

        Sprite[] doorFrames = Level1MockupBuilder.RebuildDoorSheet(DoorSheet);
        if (doorFrames != null && doorFrames.Length == 6 && doorFrames.All(s => s))
        {
            GameObject door = GameObject.Find("Lab Sliding Shutter");
            if (door)
            {
                LabPropAnimatorBuilder.RebuildDoorOnly(door, doorFrames);
                Animator animator = door.GetComponent<Animator>();
                if (animator)
                {
                    animator.applyRootMotion = false;
                    EditorUtility.SetDirty(animator);
                }
            }
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[LabAlignAnimations] Button and door now animate in place. Positions and colliders untouched.");
    }
}
#endif
