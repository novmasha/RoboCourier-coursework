using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

public sealed class MemoryLabBenchmark : MonoBehaviour
{
    public GameObject itemPrefab;

    const int BatchSize = 300;
    const int Trials = 18;
    const int TextureCycles = 5;
    const string RawPath = "MemoryLab/map-uncompressed";
    const string CompressedPath = "MemoryLab/map-compressed";

    static readonly ProfilerMarker SpawnMarker = new ProfilerMarker("Lab05.Spawn");
    static readonly ProfilerMarker ReleaseMarker = new ProfilerMarker("Lab05.Release");
    static readonly ProfilerMarker CopyMarker = new ProfilerMarker("Lab05.PreviewTextureCopy");
    static readonly CultureInfo CsvCulture = CultureInfo.InvariantCulture;

    readonly GameObject[] items = new GameObject[BatchSize];
    readonly Stopwatch stopwatch = new Stopwatch();
    readonly List<Texture2D> textureCopies = new List<Texture2D>();
    readonly List<Texture2D> pendingDestruction = new List<Texture2D>();
    string status = "Подготовка замеров";
    string output;
    Texture2D rawPreview;
    Texture2D compressedPreview;

    IEnumerator Start()
    {
#if UNITY_EDITOR
        output = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Lab05-results");
#else
        output = Path.Combine(Application.persistentDataPath, "Lab05-results");
#endif
        Directory.CreateDirectory(output);

        GameObject sample = Instantiate(itemPrefab);
        Destroy(sample);
        yield return null;
        yield return null;

        var poolResults = new StringBuilder(
            "mode,trial,items,spawn_ms,release_api_ms,managed_thread_alloc_bytes,unity_total_start_bytes,unity_total_active_bytes,unity_total_after_bytes,retained_items,measured_item_bytes\n");
        yield return RunItems(null, poolResults);
        yield return RunItems(new ItemPool(itemPrefab, transform, BatchSize), poolResults);
        File.WriteAllText(Path.Combine(output, "Pool-results.csv"), poolResults.ToString());

        var lifecycle = new StringBuilder(
            "mode,cycle,tracked_live_copies,copy_runtime_bytes,copy_pixel_bytes,unity_total_bytes,mono_used_bytes\n");
        yield return RunTextureLifetime(true, lifecycle);
        yield return RunTextureLifetime(false, lifecycle);
        File.WriteAllText(Path.Combine(output, "Texture-lifetime.csv"), lifecycle.ToString());

        status = "Сравнение импорта текстур";
        var rawRequest = Resources.LoadAsync<Texture2D>(RawPath);
        yield return rawRequest;
        rawPreview = rawRequest.asset as Texture2D;
        var compressedRequest = Resources.LoadAsync<Texture2D>(CompressedPath);
        yield return compressedRequest;
        compressedPreview = compressedRequest.asset as Texture2D;
        if (rawPreview == null || compressedPreview == null)
            throw new InvalidOperationException("Lab 5 comparison textures could not be loaded.");

        var compression = new StringBuilder("mode,width,height,texture_format,graphics_format,mip_count,pixel_bytes,profiler_bytes\n");
        AddTexture(compression, "uncompressed", rawPreview);
        AddTexture(compression, "compressed", compressedPreview);
        File.WriteAllText(Path.Combine(output, "Compression-results.csv"), compression.ToString());

        status = "Замеры сохранены. Можно выключить Play Mode.";
        yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "MemoryLab-compression.png"));
    }

    IEnumerator RunItems(ItemPool pool, StringBuilder csv)
    {
        string mode = pool == null ? "instantiate_destroy" : "object_pool";
        status = pool == null ? "Создание и удаление объектов" : "Повторное использование объектов";
        long startMemory = Profiler.GetTotalAllocatedMemoryLong();

        // Warm both paths before recording. The pool also records its initial allocation separately.
        stopwatch.Restart();
        if (pool != null)
            pool.Prewarm(BatchSize);
        stopwatch.Stop();
        if (pool != null)
        {
            csv.AppendFormat(CsvCulture, "{0},0,{1},{2:F6},0,-1,{3},{4},{4},{5},0\n",
                "pool_prewarm", BatchSize, stopwatch.Elapsed.TotalMilliseconds,
                startMemory, Profiler.GetTotalAllocatedMemoryLong(), pool.Count);
        }

        for (int trial = 0; trial <= Trials; trial++)
        {
            startMemory = Profiler.GetTotalAllocatedMemoryLong();
            long allocationStart = ThreadAllocations();
            stopwatch.Restart();
            using (SpawnMarker.Auto())
            {
                for (int i = 0; i < items.Length; i++)
                {
                    Vector3 position = new Vector3(i % 20 - 9.5f, i / 20 - 7f, 0f) * .75f;
                    items[i] = pool == null
                        ? Instantiate(itemPrefab, position, Quaternion.identity, transform)
                        : pool.Take(position);
                }
            }
            stopwatch.Stop();
            double spawn = stopwatch.Elapsed.TotalMilliseconds;
            long spawnAllocations = AllocationDelta(allocationStart, ThreadAllocations());

            yield return null;

            long activeMemory = Profiler.GetTotalAllocatedMemoryLong();
            long itemBytes = trial == 1 ? MeasureItems() : 0;
            allocationStart = ThreadAllocations();
            stopwatch.Restart();
            using (ReleaseMarker.Auto())
            {
                for (int i = 0; i < items.Length; i++)
                {
                    if (pool == null)
                        Destroy(items[i]);
                    else
                        pool.Return(items[i]);
                    items[i] = null;
                }
            }
            stopwatch.Stop();
            double release = stopwatch.Elapsed.TotalMilliseconds;
            long releaseAllocations = AllocationDelta(allocationStart, ThreadAllocations());
            long allocated = spawnAllocations < 0 || releaseAllocations < 0
                ? -1 : spawnAllocations + releaseAllocations;

            // Destroy is deferred, so measure after the frame has ended.
            yield return null;
            if (trial > 0)
            {
                csv.AppendFormat(CsvCulture, "{0},{1},{2},{3:F6},{4:F6},{5},{6},{7},{8},{9},{10}\n",
                    mode, trial, BatchSize, spawn, release, allocated, startMemory, activeMemory,
                    Profiler.GetTotalAllocatedMemoryLong(), pool == null ? 0 : pool.Count, itemBytes);
            }
        }

        pool?.Dispose();
        yield return null;
    }

    IEnumerator RunTextureLifetime(bool retain, StringBuilder csv)
    {
        string mode = retain ? "retained" : "released_each_cycle";
        status = retain ? "Ресурсы остаются занятыми" : "Ресурсы освобождаются после использования";

        for (int cycle = 1; cycle <= TextureCycles; cycle++)
        {
            var request = Resources.LoadAsync<Texture2D>(RawPath);
            yield return request;
            var asset = request.asset as Texture2D;
            if (asset == null)
                throw new InvalidOperationException("Lab 5 preview texture could not be loaded.");

            using (CopyMarker.Auto())
            {
                var copy = new Texture2D(asset.width, asset.height, asset.graphicsFormat, TextureCreationFlags.None);
                Graphics.CopyTexture(asset, copy);
                textureCopies.Add(copy);
            }

            yield return null;
            // The request and original asset are released in both modes.
            Resources.UnloadAsset(asset);
            asset = null;
            request = null;
            if (!retain)
                DestroyCopies();

            yield return null;
            VerifyDestruction();
            AddLifetime(csv, mode, cycle);
        }

        if (retain)
        {
            DestroyCopies();
            yield return null;
            yield return Resources.UnloadUnusedAssets();
            VerifyDestruction();
            AddLifetime(csv, "retained_cleanup", 0);
        }
    }

    void AddLifetime(StringBuilder csv, string mode, int cycle)
    {
        long runtimeBytes = 0;
        long pixelBytes = 0;
        foreach (Texture2D texture in textureCopies)
        {
            runtimeBytes += Profiler.GetRuntimeMemorySizeLong(texture);
            pixelBytes += PixelBytes(texture);
        }
        csv.AppendFormat(CsvCulture, "{0},{1},{2},{3},{4},{5},{6}\n", mode, cycle,
            textureCopies.Count, runtimeBytes, pixelBytes, Profiler.GetTotalAllocatedMemoryLong(),
            Profiler.GetMonoUsedSizeLong());
    }

    void DestroyCopies()
    {
        foreach (Texture2D copy in textureCopies)
        {
            pendingDestruction.Add(copy);
            Destroy(copy);
        }
        textureCopies.Clear();
    }

    void VerifyDestruction()
    {
        foreach (Texture2D copy in pendingDestruction)
            if (copy != null)
                throw new InvalidOperationException("A released lab texture is still alive after the frame.");

        pendingDestruction.Clear();
    }

    long MeasureItems()
    {
        long size = 0;
        foreach (GameObject item in items)
        {
            size += Profiler.GetRuntimeMemorySizeLong(item);
            size += Profiler.GetRuntimeMemorySizeLong(item.transform);
            size += Profiler.GetRuntimeMemorySizeLong(item.GetComponent<MeshFilter>());
            size += Profiler.GetRuntimeMemorySizeLong(item.GetComponent<MeshRenderer>());
        }
        return size;
    }

    static long ThreadAllocations()
    {
        try { return GC.GetAllocatedBytesForCurrentThread(); }
        catch (NotSupportedException) { return -1; }
        catch (NotImplementedException) { return -1; }
    }

    static long AllocationDelta(long before, long after) =>
        before < 0 || after < 0 ? -1 : after - before;

    static long PixelBytes(Texture2D texture) =>
        GraphicsFormatUtility.ComputeMipmapSize(texture.width, texture.height, 1, texture.graphicsFormat);

    static void AddTexture(StringBuilder csv, string mode, Texture2D texture)
    {
        csv.AppendFormat(CsvCulture, "{0},{1},{2},{3},{4},{5},{6},{7}\n", mode, texture.width, texture.height,
            texture.format, texture.graphicsFormat, texture.mipmapCount, PixelBytes(texture),
            Profiler.GetRuntimeMemorySizeLong(texture));
    }

    void OnGUI()
    {
        GUI.Label(new Rect(20, 15, Screen.width - 40, 26), status);
        if (rawPreview == null || compressedPreview == null)
            return;

        float size = Mathf.Min((Screen.width - 60) * .5f, Screen.height - 107);
        if (size <= 0f)
            return;

        GUI.Label(new Rect(20, 50, size, 22), "Без компрессии");
        GUI.Label(new Rect(40 + size, 50, size, 22), "С компрессией");
        GUI.DrawTexture(new Rect(20, 76, size, size), rawPreview, ScaleMode.ScaleToFit);
        GUI.DrawTexture(new Rect(40 + size, 76, size, size), compressedPreview, ScaleMode.ScaleToFit);
    }

    void OnDestroy()
    {
        DestroyCopies();
    }

    sealed class ItemPool
    {
        readonly GameObject prefab;
        readonly Transform parent;
        readonly Stack<GameObject> available;

        public ItemPool(GameObject prefab, Transform parent, int capacity)
        {
            this.prefab = prefab;
            this.parent = parent;
            available = new Stack<GameObject>(capacity);
        }

        public int Count => available.Count;

        public void Prewarm(int count)
        {
            for (int i = 0; i < count; i++)
                Return(Object.Instantiate(prefab, parent));
        }

        public GameObject Take(Vector3 position)
        {
            GameObject item = available.Count > 0
                ? available.Pop() : Object.Instantiate(prefab, parent);
            item.transform.position = position;
            item.SetActive(true);
            return item;
        }

        public void Return(GameObject item)
        {
            item.SetActive(false);
            available.Push(item);
        }

        public void Dispose()
        {
            while (available.Count > 0)
                Object.Destroy(available.Pop());
        }
    }
}
