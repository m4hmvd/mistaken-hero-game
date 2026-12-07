using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.EditorTools
{
    [InitializeOnLoad]
    // Editor-only helper: saves open scenes with unsaved changes every 2 minutes (not in Play mode). Toggle it in Tools > Scene Auto Save.
    internal static class SceneAutoSave
    {
        // How often to save, the menu path, and where the on/off choice is remembered.
        private const double IntervalSeconds = 120d;
        private const string ToggleMenuPath = "Tools/Scene Auto Save/Enabled";
        private static readonly string PreferenceKey = "EinabMan.SceneAutoSave." + Application.dataPath;

        private static bool enabled;
        private static double nextSaveTime;

        // Runs when the editor loads: read the on/off choice and start the timer.
        static SceneAutoSave()
        {
            enabled = EditorPrefs.GetBool(PreferenceKey, true);
            ScheduleNextSave();
            if (!Application.isBatchMode)
                EditorApplication.update += SaveWhenDue;
        }

        // Menu item: turns auto save on or off.
        [MenuItem(ToggleMenuPath)]
        private static void Toggle()
        {
            enabled = !enabled;
            EditorPrefs.SetBool(PreferenceKey, enabled);
            ScheduleNextSave();
        }

        // Shows a tick next to the menu item when auto save is on.
        [MenuItem(ToggleMenuPath, true)]
        private static bool ValidateToggle()
        {
            Menu.SetChecked(ToggleMenuPath, enabled);
            return true;
        }

        // Runs constantly in the editor: when the time is up (and it is safe), save every changed scene.
        private static void SaveWhenDue()
        {
            if (!enabled || EditorApplication.timeSinceStartup < nextSaveTime)
                return;

            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling ||
                EditorApplication.isUpdating ||
                PrefabStageUtility.GetCurrentPrefabStage() != null)
                return;

            ScheduleNextSave();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && scene.isDirty && !string.IsNullOrEmpty(scene.path) &&
                    !EditorSceneManager.IsPreviewScene(scene))
                    EditorSceneManager.SaveScene(scene);
            }
        }

        // Sets the time of the next save.
        private static void ScheduleNextSave()
        {
            nextSaveTime = EditorApplication.timeSinceStartup + IntervalSeconds;
        }
    }
}
