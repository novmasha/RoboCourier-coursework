using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public sealed class GraphicsLabBenchmark : MonoBehaviour
{
    public Camera testCamera;
    public LODGroup[] buildings;
    public Light[] realtimeLights;
    public Light[] bakedLights;

    const float WarmupSeconds = 2f;
    const float TrialSeconds = 8f;

    readonly FrameTiming[] timing = new FrameTiming[1];
    readonly StringBuilder results = new StringBuilder(
        "scenario,frames,mean_fps,mean_frame_ms,gpu_samples,mean_gpu_ms,resolution\n");
    string status = "Подготовка замеров";
    LightmapData[] lightmaps;
    int previousVSyncCount;
    int previousTargetFrameRate;
    float previousLodBias;
#if UNITY_EDITOR
    bool previousAsyncCompilation;
#endif
    bool benchmarking;
    string resultsDirectory;

    IEnumerator Start()
    {
        previousVSyncCount = QualitySettings.vSyncCount;
        previousTargetFrameRate = Application.targetFrameRate;
        previousLodBias = QualitySettings.lodBias;
#if UNITY_EDITOR
        previousAsyncCompilation = UnityEditor.ShaderUtil.allowAsyncCompilation;
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
#endif
        benchmarking = true;
        QualitySettings.vSyncCount = 0;
        QualitySettings.lodBias = 1f;
        Application.targetFrameRate = -1;
        lightmaps = LightmapSettings.lightmaps;

#if UNITY_EDITOR
        string directory = Path.GetDirectoryName(Application.dataPath);
#else
        string directory = Application.persistentDataPath;
#endif
        resultsDirectory = Path.Combine(directory, "Lab03-results-verified");
        Directory.CreateDirectory(resultsDirectory);

        yield return Measure("full_detail_realtime_shadows", 0, true, false);
        yield return Measure("lod_realtime_shadows", -1, true, false);
        yield return Measure("lod_realtime_no_shadows", -1, false, false);
        if (lightmaps != null && lightmaps.Length > 0)
            yield return Measure("lod_baked_lighting", -1, false, true);

        string file = Path.Combine(resultsDirectory, "GraphicsLab-results.csv");
        File.WriteAllText(file, results.ToString(), Encoding.UTF8);
        status = "Замеры сохранены. Можно выключить Play Mode.";
        Debug.Log("[Lab 3] " + file);
    }

    void OnDestroy()
    {
        if (!benchmarking)
            return;

        QualitySettings.vSyncCount = previousVSyncCount;
        QualitySettings.lodBias = previousLodBias;
        Application.targetFrameRate = previousTargetFrameRate;
#if UNITY_EDITOR
        UnityEditor.ShaderUtil.allowAsyncCompilation = previousAsyncCompilation;
#endif
    }

    IEnumerator Measure(string name, int forcedLod, bool shadows, bool baked)
    {
        foreach (LODGroup building in buildings)
            building.ForceLOD(forcedLod);

        LightmapSettings.lightmaps = baked ? lightmaps : System.Array.Empty<LightmapData>();
        foreach (Light light in realtimeLights)
        {
            light.enabled = !baked;
            light.shadows = shadows && light.type == LightType.Directional
                ? LightShadows.Soft : LightShadows.None;
        }
        foreach (Light light in bakedLights)
            light.enabled = baked;

        status = name;
        MoveCamera(.92f);
        float start = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - start < WarmupSeconds)
            yield return null;
#if UNITY_EDITOR
        while (UnityEditor.ShaderUtil.anythingCompiling)
            yield return null;
#endif
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(resultsDirectory, name + ".png"));
        yield return null;
        MoveCamera(0f);
        yield return null;
        yield return null;

        int frames = 0;
        int gpuSamples = 0;
        double gpuTotal = 0;
        ulong lastTiming = 0;
        start = Time.realtimeSinceStartup;
        float elapsed = 0f;
        while (elapsed < TrialSeconds)
        {
            MoveCamera(elapsed / TrialSeconds);
            FrameTimingManager.CaptureFrameTimings();
            yield return null;
            frames++;
            elapsed = Time.realtimeSinceStartup - start;
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0 &&
                timing[0].gpuFrameTime > 0 &&
                timing[0].frameStartTimestamp != lastTiming)
            {
                lastTiming = timing[0].frameStartTimestamp;
                gpuTotal += timing[0].gpuFrameTime;
                gpuSamples++;
            }
        }

        string gpu = gpuSamples > 0
            ? (gpuTotal / gpuSamples).ToString("F3", CultureInfo.InvariantCulture)
            : "";
        results.AppendFormat(CultureInfo.InvariantCulture,
            "{0},{1},{2:F2},{3:F3},{4},{5},{6}x{7}\n",
            name, frames, frames / elapsed, elapsed * 1000 / frames,
            gpuSamples, gpu, Screen.width, Screen.height);
    }

    void MoveCamera(float part)
    {
        float angle = Mathf.Lerp(-60f, 60f, part) * Mathf.Deg2Rad;
        float distance = Mathf.Lerp(24f, 100f, part);
        Vector3 center = new Vector3(0f, 3f, 0f);
        testCamera.transform.position = center +
            new Vector3(Mathf.Sin(angle) * distance, distance * .27f, -Mathf.Cos(angle) * distance);
        testCamera.transform.LookAt(center);
    }

    void OnGUI()
    {
        GUI.Label(new Rect(16, 16, Screen.width - 32, 24), status);
    }
}
