using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Level1MarketCleanup
{
    private const string FlagPath = "Library/level1_cleanup.flag";

    [InitializeOnLoadMethod]
    private static void CheckFlag()
    {
        if (!File.Exists(FlagPath)) return;
        File.Delete(FlagPath);
        EditorApplication.delayCall += Run;
    }

    private static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Level01_Market")
        {
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Level01_Market.unity", OpenSceneMode.Single);
        }

        var environment = GameObject.Find("Environment");
        if (!environment)
        {
            environment = new GameObject("Environment");
        }

        string[] roots =
        {
            "Barrier",
            "Market Cat",
            "Skye",
            "Skye (1)",
            "Skye (2)",
            "Skye (3)",
            "street1",
            "street2",
            "street2 (1)",
            "Stone Block",
            "Marked Shipping Crate"
        };

        foreach (string rootName in roots)
        {
            GameObject root = GameObject.Find(rootName);
            if (root && root.transform.parent == null)
                root.transform.SetParent(environment.transform, true);
        }

        GameObject duplicateExit = GameObject.Find("Shop Points");
        if (duplicateExit) Object.DestroyImmediate(duplicateExit);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Level 1] Market hierarchy cleaned.");
    }
}
