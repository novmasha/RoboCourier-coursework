using System.Collections;
using System.IO;
using UnityEngine;

public sealed class PathfindingLabDemo : MonoBehaviour
{
    const int PreviewSize = 32;
    const int PreviewObstacles = 28;
    const int TextureCell = 8;
    static readonly string[] AlgorithmNames = { "A*", "Дейкстра" };

    PathfindingLab preview;
    PathfindingLab.Result result;
    Texture2D texture;
    int target;
    int algorithm;
    float routeStart;
    string status = "Выполняются замеры…";

    IEnumerator Start()
    {
        preview = new PathfindingLab(PreviewSize, PreviewObstacles, 41 + PreviewSize * 100 + PreviewObstacles);
        target = PreviewSize * PreviewSize - 1;
        texture = new Texture2D(PreviewSize * TextureCell, PreviewSize * TextureCell, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        PlanRoute();

        string output = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Lab04-results");
        Directory.CreateDirectory(output);
        yield return null;
        File.WriteAllText(Path.Combine(output, "Pathfinding-results.csv"), PathfindingLab.Benchmark());
        status = "Замеры сохранены. Выберите свободную клетку, чтобы задать цель.";
        routeStart = Time.unscaledTime;
        yield return new WaitForSecondsRealtime(1.6f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "Pathfinding-demo.png"));
    }

    void PlanRoute()
    {
        result = preview.FindCached(0, target, algorithm == 0);
        routeStart = Time.unscaledTime;
        var route = new bool[PreviewSize * PreviewSize];
        foreach (int cell in result.Path)
            route[cell] = true;

        var pixels = new Color32[texture.width * texture.height];
        var floor = new Color32(38, 58, 76, 255);
        var obstacle = new Color32(93, 110, 125, 255);
        var path = new Color32(54, 196, 171, 255);
        var destination = new Color32(255, 195, 86, 255);
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < texture.width; x++)
        {
            int cell = (PreviewSize - 1 - y / TextureCell) * PreviewSize + x / TextureCell;
            var color = preview.IsWall(cell) ? obstacle : floor;
            if (route[cell]) color = path;
            if (cell == target) color = destination;
            if (x % TextureCell == 0 || y % TextureCell == 0)
                color = Color32.Lerp(color, new Color32(17, 26, 36, 255), .5f);
            pixels[y * texture.width + x] = color;
        }
        texture.SetPixels32(pixels);
        texture.Apply();
    }

    void OnGUI()
    {
        if (texture == null)
            return;

        int nextAlgorithm = GUI.Toolbar(new Rect(20, 12, 210, 26), algorithm, AlgorithmNames);
        if (nextAlgorithm != algorithm)
        {
            algorithm = nextAlgorithm;
            PlanRoute();
        }

        if (GUI.Button(new Rect(238, 12, 130, 26), "Повторить"))
            routeStart = Time.unscaledTime;

        float size = Mathf.Min(Screen.width - 40, Screen.height - 123);
        if (size <= 0f)
            return;

        var board = new Rect(20, 47, size, size);
        GUI.DrawTexture(board, texture);
        float tile = size / PreviewSize;
        Event input = Event.current;
        if (input.type == EventType.MouseDown && input.button == 0 && board.Contains(input.mousePosition))
        {
            int x = Mathf.FloorToInt((input.mousePosition.x - board.x) / tile);
            int y = Mathf.FloorToInt((input.mousePosition.y - board.y) / tile);
            int cell = y * PreviewSize + x;
            if (!preview.IsWall(cell))
            {
                target = cell;
                PlanRoute();
            }
            input.Use();
        }

        if (result.Path.Length > 0)
        {
            int index = Mathf.Min(result.Path.Length - 1, (int)((Time.unscaledTime - routeStart) * 15f));
            int cell = result.Path[index];
            var robot = new Rect(board.x + (cell % PreviewSize + .16f) * tile,
                board.y + (cell / PreviewSize + .16f) * tile, tile * .68f, tile * .68f);
            Color saved = GUI.color;
            GUI.color = new Color(.93f, .98f, 1f);
            GUI.DrawTexture(robot, Texture2D.whiteTexture);
            GUI.color = saved;
        }

        string route = result.Path.Length == 0 ? "Маршрут недоступен" :
            $"Шагов: {result.Path.Length - 1}   Обработано клеток: {result.Expanded}";
        GUI.Label(new Rect(20, board.yMax + 6, Screen.width - 30, 25), route);
        GUI.Label(new Rect(20, board.yMax + 32, Screen.width - 30, 25), status);
    }

    void OnDestroy()
    {
        if (texture != null)
            Destroy(texture);
    }
}
