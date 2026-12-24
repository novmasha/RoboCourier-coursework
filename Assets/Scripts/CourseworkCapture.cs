using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class CourseworkCapture : MonoBehaviour
{
    const string TestScene = "City_Main";
    const int MaxFrames = 24000;
    static readonly CultureInfo CsvCulture = CultureInfo.InvariantCulture;

    readonly List<Sample> samples = new List<Sample>(MaxFrames);
    readonly FrameTiming[] timingBuffer = new FrameTiming[1];

    ProfilerRecorder drawCalls;
    ProfilerRecorder usedMemory;
    ulong previousTiming;
    int firstSampleFrame;
    int captureWidth;
    int captureHeight;
    string captureSettings = "";
    string status = "F8 — начать замер";
    bool inTestScene;
    bool recording;

    struct Sample
    {
        public int Frame;
        public float ElapsedFrameMs;
        public double CpuFrameMs;
        public double MainThreadMs;
        public double GpuFrameMs;
        public long DrawCalls;
        public long UsedMemory;
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        var recorder = new GameObject("Coursework Capture");
        recorder.AddComponent<CourseworkCapture>();
        DontDestroyOnLoad(recorder);
    }
#endif

    void OnEnable()
    {
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        inTestScene = SceneManager.GetActiveScene().name == TestScene;
    }

    void OnDisable()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        DisposeRecorders();
    }

    void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (recording)
        {
            DisposeRecorders();
            samples.Clear();
            status = "Замер прерван при смене сцены. F8 — новый прогон.";
        }
        inTestScene = next.name == TestScene;
    }

    void Update()
    {
        if (!inTestScene)
            return;

        if (recording && Input.GetKeyDown(KeyCode.F9))
        {
            SaveCapture();
            return;
        }

        if (!recording && Input.GetKeyDown(KeyCode.F8))
        {
            BeginCapture();
            return;
        }

        if (!recording)
            return;

        if (Screen.width != captureWidth || Screen.height != captureHeight)
        {
            DisposeRecorders();
            samples.Clear();
            status = "Размер окна изменился. F8 — новый прогон.";
            return;
        }

        FrameTimingManager.CaptureFrameTimings();
        if (Time.frameCount < firstSampleFrame)
            return;

        var sample = new Sample
        {
            Frame = samples.Count + 1,
            ElapsedFrameMs = Time.unscaledDeltaTime * 1000f,
            DrawCalls = ValueOrMissing(drawCalls),
            UsedMemory = ValueOrMissing(usedMemory)
        };

        if (FrameTimingManager.GetLatestTimings(1, timingBuffer) > 0)
        {
            FrameTiming timing = timingBuffer[0];
            if (timing.frameStartTimestamp != previousTiming)
            {
                previousTiming = timing.frameStartTimestamp;
                sample.CpuFrameMs = timing.cpuFrameTime;
                sample.MainThreadMs = timing.cpuMainThreadFrameTime;
                sample.GpuFrameMs = timing.gpuFrameTime;
            }
        }

        samples.Add(sample);
        if (samples.Count == MaxFrames)
            SaveCapture();
    }

    void BeginCapture()
    {
        samples.Clear();
        previousTiming = 0;
        captureWidth = Screen.width;
        captureHeight = Screen.height;
        captureSettings = $"Unity: {Application.unityVersion}\n" +
            $"Scene: {TestScene}\n" +
            $"Development build: {Debug.isDebugBuild}\n" +
            $"Resolution: {captureWidth}x{captureHeight}\n" +
            $"Fullscreen mode: {Screen.fullScreenMode}\n" +
            $"Graphics API: {SystemInfo.graphicsDeviceType}\n" +
            $"CPU: {SystemInfo.processorType}\n" +
            $"GPU: {SystemInfo.graphicsDeviceName}\n" +
            $"Quality index: {QualitySettings.GetQualityLevel()}\n" +
            $"VSync: {QualitySettings.vSyncCount}\n" +
            $"Target frame rate: {Application.targetFrameRate}\n";

        drawCalls = StartCounter(ProfilerCategory.Render, "Draw Calls Count");
        usedMemory = StartCounter(ProfilerCategory.Memory, "Total Used Memory");
        firstSampleFrame = Time.frameCount + 5;
        recording = true;
    }

    static ProfilerRecorder StartCounter(ProfilerCategory category, string name)
    {
        try { return ProfilerRecorder.StartNew(category, name, 1); }
        catch (ArgumentException) { return default; }
    }

    static long ValueOrMissing(ProfilerRecorder recorder) =>
        recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;

    void DisposeRecorders()
    {
        recording = false;
        if (drawCalls.Valid) drawCalls.Dispose();
        if (usedMemory.Valid) usedMemory.Dispose();
        drawCalls = default;
        usedMemory = default;
    }

    void SaveCapture()
    {
        DisposeRecorders();
        if (samples.Count == 0)
        {
            status = "Нет кадров для сохранения. F8 — новый прогон.";
            return;
        }

        var csv = new StringBuilder("frame,elapsed_frame_ms,cpu_frame_ms,cpu_main_thread_ms,gpu_frame_ms,draw_calls,unity_used_memory_bytes\n");
        foreach (Sample sample in samples)
        {
            csv.Append(sample.Frame).Append(',')
                .Append(sample.ElapsedFrameMs.ToString("F4", CsvCulture)).Append(',')
                .Append(TimingOrBlank(sample.CpuFrameMs)).Append(',')
                .Append(TimingOrBlank(sample.MainThreadMs)).Append(',')
                .Append(TimingOrBlank(sample.GpuFrameMs)).Append(',')
                .Append(CounterOrBlank(sample.DrawCalls)).Append(',')
                .Append(CounterOrBlank(sample.UsedMemory)).Append('\n');
        }

        string filename = "coursework-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CsvCulture);
        string playerFolder = Path.GetDirectoryName(Application.dataPath);
        try
        {
            string folder = SaveFiles(playerFolder, filename, csv);
            status = "Замер сохранён в Coursework-metrics. F8 — новый прогон.";
            Debug.Log("[Coursework] " + folder);
        }
        catch (IOException)
        {
            SaveToUserFolder(filename, csv);
        }
        catch (UnauthorizedAccessException)
        {
            SaveToUserFolder(filename, csv);
        }
    }

    void SaveToUserFolder(string filename, StringBuilder csv)
    {
        try
        {
            string folder = SaveFiles(Application.persistentDataPath, filename, csv);
            status = "Замер сохранён в папке данных игры. Путь указан в Player.log.";
            Debug.Log("[Coursework] " + folder);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            status = "Ошибка сохранения замера. Подробности в Player.log.";
            Debug.LogException(error);
        }
    }

    string SaveFiles(string parent, string filename, StringBuilder csv)
    {
        string folder = Path.Combine(parent, "Coursework-metrics");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, filename + ".csv"), csv.ToString());
        File.WriteAllText(Path.Combine(folder, filename + ".txt"), captureSettings);
        return folder;
    }

    static string TimingOrBlank(double value) => value > 0 ? value.ToString("F4", CsvCulture) : "";
    static string CounterOrBlank(long value) => value >= 0 ? value.ToString(CsvCulture) : "";

    void OnGUI()
    {
        if (inTestScene && !recording)
            GUI.Label(new Rect(16, 104, Screen.width - 32, 24), status);
    }
}
