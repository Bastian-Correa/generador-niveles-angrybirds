using UnityEditor;
using UnityEditor.SceneManagement;

// * InicioEnMenu: al dar Play siempre parte en el Menú
[InitializeOnLoad]
public static class InicioEnMenu
{
    static InicioEnMenu()
    {
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Menu.unity");
    }
}
