using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EinabMan.EditorTools
{
    [InitializeOnLoad]
    internal static class SceneAutoSave
    {
        private const double IntervalSeconds = 120d;
        private const string ToggleMenuPath = "Tools/Scene Auto Save/Enabled";
        private static readonly string PreferenceKey = "EinabMan.SceneAutoSave." + Application.dataPath;

        private static bool enabled;
        private static double nextSaveTime;

        static SceneAutoSave()
        {
            enabled = EditorPrefs.GetBool(PreferenceKey, true);
            ScheduleNextSave();
            if (!Application.isBatchMode)
                EditorApplication.update += SaveWhenDue;
        }

        [MenuItem(ToggleMenuPath)]
        private static void Toggle()
        {
            enabled = !enabled;
            EditorPrefs.SetBool(PreferenceKey, enabled);
            ScheduleNextSave();
        }

        [MenuItem(ToggleMenuPath, true)]
        private static bool ValidateToggle()
        {
            Menu.SetChecked(ToggleMenuPath, enabled);
            return true;
        }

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

        private static void ScheduleNextSave()
        {
            nextSaveTime = EditorApplication.timeSinceStartup + IntervalSeconds;
        }
    }
}
