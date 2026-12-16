using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;

public sealed class PathfindingLab
{
    readonly bool[] walls;
    readonly Dictionary<(int start, int goal, bool aStar), Result> cache = new Dictionary<(int, int, bool), Result>();

    public int Size { get; }
    public int Walls { get; }

    public sealed class Result
    {
        public readonly int[] Path;
        public readonly int Expanded;

        public Result(int[] path, int expanded)
        {
            Path = path;
            Expanded = expanded;
        }
    }

    public PathfindingLab(int size, int wallPercent, int seed)
    {
        Size = size;
        walls = new bool[size * size];

        // Keep a connected staircase from start to finish on every test map.
        var candidates = new List<int>();
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            if (x != y && x != y + 1)
                candidates.Add(y * size + x);

        Walls = Math.Min(candidates.Count, walls.Length * wallPercent / 100);
        var random = new Random(seed);
        for (int i = 0; i < Walls; i++)
        {
            int pick = random.Next(i, candidates.Count);
            int cell = candidates[pick];
            candidates[pick] = candidates[i];
            candidates[i] = cell;
            walls[cell] = true;
        }
    }

    public bool IsWall(int cell) => walls[cell];

    public Result FindCached(int start, int goal, bool aStar)
    {
        var key = (start, goal, aStar);
        if (!cache.TryGetValue(key, out Result result))
        {
            result = Find(start, goal, aStar);
            cache.Add(key, result);
        }
        return result;
    }

    public Result Find(int start, int goal, bool aStar)
    {
        if (walls[start] || walls[goal])
            return new Result(Array.Empty<int>(), 0);

        int[] distances = new int[walls.Length];
        int[] parents = new int[walls.Length];
        Array.Fill(distances, int.MaxValue);
        var frontier = new SortedSet<(int priority, int estimate, int cell)>();
        distances[start] = 0;
        int estimate = aStar ? Manhattan(start, goal) : 0;
        frontier.Add((estimate, estimate, start));
        int expanded = 0;

        while (frontier.Count > 0)
        {
            var next = frontier.Min;
            frontier.Remove(next);
            int cell = next.cell;
            expanded++;
            if (cell == goal)
            {
                var path = new int[distances[goal] + 1];
                for (int i = path.Length - 1; i >= 0; i--)
                {
                    path[i] = cell;
                    if (i > 0)
                        cell = parents[cell];
                }
                return new Result(path, expanded);
            }

            int column = cell % Size;
            int candidateDistance = distances[cell] + 1;
            if (column > 0) Visit(cell - 1);
            if (column + 1 < Size) Visit(cell + 1);
            if (cell >= Size) Visit(cell - Size);
            if (cell < walls.Length - Size) Visit(cell + Size);

            void Visit(int neighbor)
            {
                if (walls[neighbor] || candidateDistance >= distances[neighbor])
                    return;

                int h = aStar ? Manhattan(neighbor, goal) : 0;
                if (distances[neighbor] != int.MaxValue)
                    frontier.Remove((distances[neighbor] + h, h, neighbor));
                distances[neighbor] = candidateDistance;
                parents[neighbor] = cell;
                frontier.Add((candidateDistance + h, h, neighbor));
            }
        }
        return new Result(Array.Empty<int>(), expanded);
    }

    int Manhattan(int first, int second) =>
        Math.Abs(first % Size - second % Size) + Math.Abs(first / Size - second / Size);

    public void Validate(Result result, int start, int goal)
    {
        if (result.Path.Length == 0 || result.Path[0] != start || result.Path[result.Path.Length - 1] != goal)
            throw new InvalidOperationException("The generated benchmark map must be reachable.");
        for (int i = 0; i < result.Path.Length; i++)
        {
            if (walls[result.Path[i]] || (i > 0 && Manhattan(result.Path[i - 1], result.Path[i]) != 1))
                throw new InvalidOperationException("The path crosses a wall or contains an invalid step.");
        }
    }

    public static string Benchmark()
    {
        const int trials = 21;
        const int cacheBatch = 2048;
        var csv = new StringBuilder("size,obstacle_percent,obstacles,seed,steps,dijkstra_expanded,astar_expanded,dijkstra_median_ms,astar_median_ms,astar_cached_median_ms,trials\n");
        var watch = new Stopwatch();

        foreach (int size in new[] { 32, 64, 128 })
        foreach (int percent in new[] { 12, 28 })
        {
            int seed = 41 + size * 100 + percent;
            var map = new PathfindingLab(size, percent, seed);
            int goal = size * size - 1;

            Result dijkstra = map.Find(0, goal, false);
            Result astar = map.FindCached(0, goal, true);
            map.Validate(dijkstra, 0, goal);
            map.Validate(astar, 0, goal);
            if (dijkstra.Path.Length != astar.Path.Length || astar.Path.Length - 1 != 2 * (size - 1))
                throw new InvalidOperationException("Unexpected shortest path length.");

            for (int i = 0; i < 4; i++)
            {
                map.Find(0, goal, false);
                map.Find(0, goal, true);
            }

            var dijkstraTimes = new double[trials];
            var astarTimes = new double[trials];
            var cachedTimes = new double[trials];
            for (int i = 0; i < trials; i++)
            {
                if (i % 2 == 0)
                {
                    dijkstraTimes[i] = TimeSearch(false);
                    astarTimes[i] = TimeSearch(true);
                }
                else
                {
                    astarTimes[i] = TimeSearch(true);
                    dijkstraTimes[i] = TimeSearch(false);
                }

                watch.Restart();
                for (int repeat = 0; repeat < cacheBatch; repeat++)
                    map.FindCached(0, goal, true);
                watch.Stop();
                cachedTimes[i] = watch.Elapsed.TotalMilliseconds / cacheBatch;
            }

            csv.AppendFormat(CultureInfo.InvariantCulture,
                "{0},{1},{2},{3},{4},{5},{6},{7:F6},{8:F6},{9:F6},{10}\n",
                size, percent, map.Walls, seed, astar.Path.Length - 1, dijkstra.Expanded, astar.Expanded,
                Median(dijkstraTimes), Median(astarTimes), Median(cachedTimes), trials);

            double TimeSearch(bool useAStar)
            {
                watch.Restart();
                map.Find(0, goal, useAStar);
                watch.Stop();
                return watch.Elapsed.TotalMilliseconds;
            }
        }
        return csv.ToString();
    }

    static double Median(double[] values)
    {
        Array.Sort(values);
        return values[values.Length / 2];
    }
}
