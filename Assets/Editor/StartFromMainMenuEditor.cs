using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class StartFromMainMenuEditor
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

    static StartFromMainMenuEditor()
    {
        EditorApplication.delayCall += ConfigurePlayModeStartScene;
    }

    private static void ConfigurePlayModeStartScene()
    {
        SceneAsset mainMenuScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
        if (mainMenuScene != null)
        {
            EditorSceneManager.playModeStartScene = mainMenuScene;
        }
    }
}
