using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class GraphicsLabSetup
{
    const string SceneFolder = "Assets/Scenes/Lab03";
    const string ScenePath = SceneFolder + "/GraphicsLab.unity";
    const string BuildingPath =
        "Assets/Fries and Seagull/City 03/Prefabs/Building/Building 1.prefab";

    [MenuItem("Лабораторные/№3 — открыть или создать тестовую сцену")]
    static void OpenOrCreate()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
        {
            EditorSceneManager.OpenScene(ScenePath);
            return;
        }

        var source = AssetDatabase.LoadAssetAtPath<GameObject>(BuildingPath);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (source == null || shader == null)
        {
            Debug.LogError("[Lab 3] Не найден префаб здания или шейдер URP Lit.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(SceneFolder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Lab03");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.22f, .25f, .30f);

        var lighting = new LightingSettings
        {
            bakedGI = true,
            lightmapResolution = 4,
            lightmapMaxSize = 512,
            directSampleCount = 16,
            indirectSampleCount = 64,
            environmentSampleCount = 16
        };
        AssetDatabase.CreateAsset(lighting, SceneFolder + "/GraphicsLabLighting.lighting");
        Lightmapping.lightingSettings = lighting;

        Material block = SaveMaterial("BuildingSilhouette", shader, new Color(.25f, .37f, .45f));
        Material ground = SaveMaterial("Ground", shader, new Color(.27f, .28f, .30f));
        Box("Ground", null, new Vector3(0f, -.3f, 0f), new Vector3(76f, .6f, 76f), ground);

        Camera camera = new GameObject("Lab Camera").AddComponent<Camera>();
        camera.transform.position = new Vector3(0f, 9f, -26f);
        camera.transform.LookAt(Vector3.up * 3f);
        camera.farClipPlane = 180f;

        var benchmark = new GameObject("Graphics Lab").AddComponent<GraphicsLabBenchmark>();
        benchmark.testCamera = camera;
        benchmark.realtimeLights = MakeLights("Realtime ", LightmapBakeType.Realtime, false);
        benchmark.bakedLights = MakeLights("Baked ", LightmapBakeType.Baked, true);

        var count = 0;
        benchmark.buildings = new LODGroup[36];
        for (int z = 0; z < 6; z++)
            for (int x = 0; x < 6; x++)
                benchmark.buildings[count++] = MakeBuilding(source, block,
                    new Vector3((x - 2.5f) * 11f, 0f, (z - 2.5f) * 11f));

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        BakeLighting();
    }

    [MenuItem("Лабораторные/№3 — запечь освещение")]
    static void BakeLighting()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || Lightmapping.isRunning)
            return;

        Lightmapping.bakeCompleted += SaveBake;
        if (!Lightmapping.BakeAsync())
        {
            Lightmapping.bakeCompleted -= SaveBake;
            Debug.LogWarning("[Lab 3] Запекание не запустилось.");
        }
    }

    static void SaveBake()
    {
        Lightmapping.bakeCompleted -= SaveBake;
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            return;

        EditorSceneManager.SaveScene(scene);
        if (LightmapSettings.lightmaps?.Length > 0)
            Debug.Log("[Lab 3] Запекание готово. Нажмите Play для замеров.");
        else
            Debug.LogWarning("[Lab 3] Запекание завершилось без карт освещения.");
    }

    static Material SaveMaterial(string name, Shader shader, Color color)
    {
        var material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, SceneFolder + "/" + name + ".mat");
        return material;
    }

    static LODGroup MakeBuilding(GameObject source, Material block, Vector3 position)
    {
        GameObject root = new GameObject("Building LOD");
        root.transform.position = position;
        GameObject detail = Object.Instantiate(source, root.transform);
        detail.name = "LOD 0 — исходная модель";
        var renderers = detail.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = GetBounds(renderers);
        detail.transform.localScale *= 7f / Mathf.Max(bounds.size.y, .01f);
        bounds = GetBounds(renderers);
        detail.transform.position += position -
            new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        bounds = GetBounds(renderers);
        foreach (MeshRenderer renderer in renderers)
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.ContributeGI);

        Vector3 s = bounds.size;
        var pedestal = Box("LOD 1 — основание", root.transform,
            new Vector3(0f, s.y * .13f, 0f), new Vector3(s.x, s.y * .26f, s.z), block);
        var tower = Box("LOD 1 — корпус", root.transform,
            new Vector3(0f, s.y * .63f, 0f), new Vector3(s.x * .85f, s.y * .74f, s.z * .85f), block);
        var silhouette = Box("LOD 2 — силуэт", root.transform,
            new Vector3(0f, s.y * .5f, 0f), s, block);

        var group = root.AddComponent<LODGroup>();
        group.SetLODs(new[]
        {
            new LOD(.19f, renderers),
            new LOD(.075f, new Renderer[] { pedestal, tower }),
            new LOD(.012f, new Renderer[] { silhouette })
        });
        group.RecalculateBounds();
        return group;
    }

    static Bounds GetBounds(MeshRenderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        foreach (MeshRenderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static Renderer Box(string name, Transform parent, Vector3 center, Vector3 size, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = center;
        box.transform.localScale = size;
        Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        Renderer renderer = box.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.ContributeGI);
        return renderer;
    }

    static Light[] MakeLights(string prefix, LightmapBakeType bake, bool enabled)
    {
        Light sun = new GameObject(prefix + "Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(43f, -34f, 0f);
        sun.intensity = 1.2f;
        sun.shadows = LightShadows.Soft;

        Light fill = new GameObject(prefix + "Fill").AddComponent<Light>();
        fill.type = LightType.Point;
        fill.transform.position = new Vector3(-8f, 8f, -6f);
        fill.color = new Color(.55f, .73f, 1f);
        fill.range = 29f;
        fill.intensity = 7f;
        foreach (Light light in new[] { sun, fill })
        {
            light.lightmapBakeType = bake;
            light.enabled = enabled;
        }
        return new[] { sun, fill };
    }
}
