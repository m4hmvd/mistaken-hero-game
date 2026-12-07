#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EinabMan.Items;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Editor-only helper: builds the animations and animators for the lab door, button and suit case. It never runs in the game.
public static class LabPropAnimatorBuilder
{
    private const string Folder = "Assets/Environment/Props/Level 01/Animations";

    // Builds all three props for the current scene and returns the suit case.
    public static SuitDisplay BuildForScene(
        GameObject door, Sprite[] doorFrames,
        GameObject button, Sprite[] buttonFrames,
        GameObject suit, Sprite suitClosed, Sprite suitOpen)
    {
        EnsureFolder(Folder);
        BuildDoor(door, doorFrames);
        BuildButton(button, buttonFrames);
        SuitDisplay suitDisplay = BuildSuit(suit, suitClosed, suitOpen);
        AssetDatabase.SaveAssets();
        return suitDisplay;
    }

    // Builds the door's opening animation.
    private static void BuildDoor(GameObject door, Sprite[] frames)
    {
        if (!door || frames == null || frames.Length < 2) return;

        AnimationClip closed = CreateClip(Folder + "/Lab Door Closed.anim", new[] { frames[0] }, 1f, true);
        AnimationClip opening = CreateClip(Folder + "/Lab Door Opening.anim", frames, 5f, false);
        if (!closed || !opening) return;

        RuntimeAnimatorController controller = CreateController(
            Folder + "/Lab Door.controller", "Open", "Closed", closed, "Opening", opening);
        Animator animator = EnsureAnimator(door);
        animator.runtimeAnimatorController = controller;

        Gate gate = door.GetComponent<Gate>();
        if (gate)
        {
            gate.animator = animator;
            gate.ConfigureOpening(frames, opening.length);
            EditorUtility.SetDirty(gate);
        }
        EditorUtility.SetDirty(animator);
    }

    // Rebuilds only the button's animation.
    public static void RebuildButtonOnly(GameObject button, Sprite[] frames)
    {
        BuildButton(button, frames);
        AssetDatabase.SaveAssets();
    }

    // Rebuilds only the door's animation.
    public static void RebuildDoorOnly(GameObject door, Sprite[] frames)
    {
        BuildDoor(door, frames);
        SpriteRenderer renderer = door ? door.GetComponent<SpriteRenderer>() : null;
        if (renderer && frames != null && frames.Length > 0)
        {
            renderer.sprite = frames[0];
            EditorUtility.SetDirty(renderer);
        }
        Animator animator = door ? door.GetComponent<Animator>() : null;
        if (animator)
        {
            animator.applyRootMotion = false;
            EditorUtility.SetDirty(animator);
        }
        AssetDatabase.SaveAssets();
    }

    // Builds the button's idle and press animations.
    private static void BuildButton(GameObject button, Sprite[] frames)
    {
        if (!button || frames == null) return;

        Sprite[] valid = frames.Where(s => s).ToArray();
        Sprite idleFrame = valid.Where(s => s.rect.y > 0).OrderBy(s => s.rect.x).FirstOrDefault();
        Sprite[] pressFrames = valid.Where(s => s.rect.y == 0).OrderBy(s => s.rect.x).ToArray();
        if (!idleFrame || pressFrames.Length == 0) return;

        AnimationClip idle = CreateClip(Folder + "/Lab Button Idle.anim", new[] { idleFrame }, 1f, false);
        AnimationClip press = CreateClip(Folder + "/Lab Button Press.anim", pressFrames, 8f, false);
        if (!idle || !press) return;

        RuntimeAnimatorController controller = CreateController(
            Folder + "/Lab Button.controller", "Press", "Idle", idle, "Pressed", press);
        Animator animator = EnsureAnimator(button);
        animator.runtimeAnimatorController = controller;

        SpriteRenderer renderer = button.GetComponent<SpriteRenderer>();
        if (renderer)
        {
            renderer.sprite = idleFrame;
            EditorUtility.SetDirty(renderer);
        }

        LabDoorButton script = button.GetComponent<LabDoorButton>();
        if (script)
        {
            script.animator = animator;
            EditorUtility.SetDirty(script);
        }
        EditorUtility.SetDirty(animator);
    }

    // Builds the suit case's closed and open states.
    private static SuitDisplay BuildSuit(GameObject suit, Sprite closedSprite, Sprite openSprite)
    {
        if (!suit || !closedSprite || !openSprite) return null;

        AnimationClip closed = CreateClip(Folder + "/Suit Display Closed.anim", new[] { closedSprite }, 1f, true);
        AnimationClip opening = CreateClip(Folder + "/Suit Display Opening.anim",
            new[] { closedSprite, openSprite }, 4f, false);
        if (!closed || !opening) return null;

        RuntimeAnimatorController controller = CreateController(
            Folder + "/Suit Display.controller", "Open", "Closed", closed, "Opening", opening);
        Animator animator = EnsureAnimator(suit);
        animator.runtimeAnimatorController = controller;

        SuitDisplay script = suit.GetComponent<SuitDisplay>();
        if (!script) script = suit.AddComponent<SuitDisplay>();
        script.animator = animator;
        EditorUtility.SetDirty(script);
        EditorUtility.SetDirty(animator);
        return script;
    }

    // Adds an animator if the object has none.
    private static Animator EnsureAnimator(GameObject target)
    {
        Animator animator = target.GetComponent<Animator>();
        if (!animator) animator = target.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.updateMode = AnimatorUpdateMode.Normal;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return animator;
    }

    // Creates an animation clip from a list of frames.
    private static AnimationClip CreateClip(string path, Sprite[] frames, float fps, bool loop)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(path)) AssetDatabase.DeleteAsset(path);
        AnimationClip clip = new AnimationClip { frameRate = fps, name = Path.GetFileNameWithoutExtension(path) };
        List<ObjectReferenceKeyframe> keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < frames.Length; i++)
        {
            if (!frames[i]) continue;
            keys.Add(new ObjectReferenceKeyframe { time = keys.Count / fps, value = frames[i] });
        }
        if (keys.Count == 0)
        {
            Debug.LogError("[LabPropAnimator] No sprites for " + path);
            return null;
        }
        if (keys.Count == 1)
            keys.Add(new ObjectReferenceKeyframe { time = 0.1f, value = keys[0].value });

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AssetDatabase.CreateAsset(clip, path);
        return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
    }

    // Creates an animator that plays the idle clip and switches to the action clip on a trigger.
    private static RuntimeAnimatorController CreateController(string path, string trigger,
        string defaultName, AnimationClip defaultClip, string actionName, AnimationClip actionClip)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path)) AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;

        AnimatorState idle = machine.AddState(defaultName);
        idle.motion = defaultClip;
        AnimatorState action = machine.AddState(actionName);
        action.motion = actionClip;
        machine.defaultState = idle;

        AnimatorStateTransition transition = idle.AddTransition(action);
        transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        transition.hasExitTime = false;
        transition.exitTime = 0f;
        transition.duration = 0f;
        transition.hasFixedDuration = false;
        transition.canTransitionToSelf = false;
        AssetDatabase.SaveAssets();
        return controller;
    }

    // Creates a project folder if it does not exist.
    private static void EnsureFolder(string path)
    {
        if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
#endif
