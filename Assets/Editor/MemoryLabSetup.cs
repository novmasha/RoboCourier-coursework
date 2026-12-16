using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MemoryLabSetup
{
    const string SceneFolder = "Assets/Scenes/Lab05";
    const string ScenePath = SceneFolder + "/MemoryLab.unity";
    const string TextureFolder = "Assets/Resources/MemoryLab";
    const string SourceTexture = "Assets/Resources/OrderPreviews/city-layout.png";

    [MenuItem("Лабораторные/№5 — открыть или создать тестовую сцену")]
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

        if (!AssetDatabase.IsValidFolder(SceneFolder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Lab05");
        if (!AssetDatabase.IsValidFolder(TextureFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "MemoryLab");

        ImportTexture("map-uncompressed", TextureImporterFormat.RGBA32);
        ImportTexture("map-compressed", TextureImporterFormat.DXT1);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var camera = new GameObject("Lab Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.07f, .10f, .14f);
        camera.transform.position = new Vector3(0f, 0f, -20f);
        camera.orthographic = true;
        camera.orthographicSize = 9f;

        var benchmark = new GameObject("Memory Lab").AddComponent<MemoryLabBenchmark>();
        benchmark.itemPrefab = CreateItemPrefab();
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
    }

    static GameObject CreateItemPrefab()
    {
        const string path = SceneFolder + "/PoolItem.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
            return existing;

        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        var material = new Material(shader) { color = new Color(.28f, .76f, .72f) };
        AssetDatabase.CreateAsset(material, SceneFolder + "/PoolItem.mat");
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = "Pool Item";
        item.transform.localScale = Vector3.one * .52f;
        item.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(item.GetComponent<Collider>());
        var prefab = PrefabUtility.SaveAsPrefabAsset(item, path);
        Object.DestroyImmediate(item);
        return prefab;
    }

    static void ImportTexture(string name, TextureImporterFormat format)
    {
        string path = TextureFolder + "/" + name + ".png";
        if (AssetImporter.GetAtPath(path) == null && !AssetDatabase.CopyAsset(SourceTexture, path))
            throw new System.InvalidOperationException("Could not copy the Lab 5 source texture.");

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.alphaSource = TextureImporterAlphaSource.None;
        importer.npotScale = TextureImporterNPOTScale.ToNearest;
        importer.mipmapEnabled = false;
        importer.isReadable = false;
        importer.maxTextureSize = 1024;
        importer.textureCompression = format == TextureImporterFormat.RGBA32
            ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "Standalone",
            overridden = true,
            maxTextureSize = 1024,
            format = format,
            textureCompression = importer.textureCompression
        });
        importer.SaveAndReimport();
    }
}
