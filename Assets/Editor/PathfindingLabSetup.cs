using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PathfindingLabSetup
{
    const string Folder = "Assets/Scenes/Lab04";
    const string ScenePath = Folder + "/PathfindingLab.unity";

    [MenuItem("Лабораторные/№4 — открыть или создать тестовую сцену")]
    static void OpenOrCreate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            EditorSceneManager.OpenScene(ScenePath);
            return;
        }

        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Lab04");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var camera = new GameObject("Lab Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.07f, .10f, .14f);
        new GameObject("Pathfinding Lab").AddComponent<PathfindingLabDemo>();
        EditorSceneManager.SaveScene(scene, ScenePath);
    }
}
