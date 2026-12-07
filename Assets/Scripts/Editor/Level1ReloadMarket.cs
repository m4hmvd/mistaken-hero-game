using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class Level1ReloadMarket
{
    private const string FlagPath = "Library/reload_market.flag";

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
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Level01_Market.unity", OpenSceneMode.Single);
        EditorSceneManager.SaveScene(scene);
    }
}
