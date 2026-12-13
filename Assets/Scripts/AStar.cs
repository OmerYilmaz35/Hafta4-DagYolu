using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 4. Hafta Ödevi (Dağ Yolu) — TODO 3:
/// 8 komşuluk, köşe kesme yasağı, Oktil ve Manhattan sezgiselleri,
/// ikili yığın (MinHeap) açık listesi ve isteğe bağlı yol düzeltme.
/// </summary>
public class AStar
{
    public enum SearchMode { AStar, Dijkstra, Greedy }
    public enum HeuristicType { Octile, Manhattan, Euclidean }

    public SearchMode mode = SearchMode.AStar;
    public HeuristicType heuristic = HeuristicType.Octile;
    public float weight = 1f;

    public readonly HashSet<Vector2Int> Closed = new();
    public int Expanded { get; private set; }
    public float LastPathCost { get; private set; }

    static readonly Vector2Int[] Dirs8 =
    {
        new(0, 1), new(1, 0), new(0, -1), new(-1, 0),       // 4 ana yön
        new(1, 1), new(1, -1), new(-1, -1), new(-1, 1)      // 4 çapraz yön
    };

    class Node : IComparable<Node>
    {
        public Vector2Int cell;
        public float g, h, f;
        public Node parent;

        public int CompareTo(Node other)
        {
            int cmp = f.CompareTo(other.f);
            if (cmp != 0) return cmp;
            return h.CompareTo(other.h); // eşitlikte küçük h
        }
    }

    public List<Vector2Int> FindPath(GridMap grid, Vector2Int start, Vector2Int goal)
    {
        Closed.Clear();
        Expanded = 0;
        LastPathCost = 0f;

        if (!grid.IsWalkable(start) || !grid.IsWalkable(goal))
            return null;

        var open = new MinHeap<Node>();
        var bestG = new Dictionary<Vector2Int, float> { [start] = 0f };

        float h0 = H(start, goal);
        open.Push(new Node { cell = start, g = 0f, h = h0, f = F(0f, h0) });

        while (open.Count > 0)
        {
            Node current = open.Pop();
            if (Closed.Contains(current.cell)) continue;

            Closed.Add(current.cell);
            Expanded++;

            if (current.cell == goal)
            {
                LastPathCost = current.g;
                return Retrace(current);
            }

            foreach (Vector2Int d in Dirs8)
            {
                Vector2Int next = current.cell + d;
                if (!grid.IsWalkable(next) || Closed.Contains(next)) continue;

                // TODO 3: Köşe kesme yasağı — çapraz adım için iki yandaki hücre de yürünebilir olmalı
                if (d.x != 0 && d.y != 0)
                {
                    if (!grid.IsWalkable(new Vector2Int(current.cell.x + d.x, current.cell.y)) ||
                        !grid.IsWalkable(new Vector2Int(current.cell.x, current.cell.y + d.y)))
                        continue;
                }

                float newG = current.g + grid.StepCost(current.cell, next);
                if (!bestG.TryGetValue(next, out float oldG) || newG < oldG)
                {
                    bestG[next] = newG;
                    float h = H(next, goal);
                    open.Push(new Node { cell = next, g = newG, h = h, f = F(newG, h), parent = current });
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Ek Görev (+5): Yol düzeltme (aradaki düz/benzer maliyetli gereksiz ara düğümleri sadeleştirir).
    /// </summary>
    public static List<Vector2Int> SmoothPath(GridMap grid, List<Vector2Int> path)
    {
        if (path == null || path.Count <= 2) return path;

        var result = new List<Vector2Int> { path[0] };
        int i = 0;

        while (i < path.Count - 1)
        {
            int furthest = i + 1;
            for (int j = path.Count - 1; j > i + 1; j--)
            {
                if (IsClearAndCheap(grid, path[i], path[j]))
                {
                    furthest = j;
                    break;
                }
            }
            result.Add(path[furthest]);
            i = furthest;
        }
        return result;
    }

    static bool IsClearAndCheap(GridMap grid, Vector2Int a, Vector2Int b)
    {
        int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)) * 2;
        if (steps <= 0) return true;
        float maxAllowed = Mathf.Max(grid.Cost(a), grid.Cost(b)) + 0.35f;

        for (int s = 1; s < steps; s++)
        {
            float t = s / (float)steps;
            Vector2Int c = new(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t)));
            if (!grid.IsWalkable(c) || grid.Cost(c) > maxAllowed)
                return false;
        }
        return true;
    }

    float F(float g, float h) => mode == SearchMode.Greedy ? h : g + weight * h;

    float H(Vector2Int a, Vector2Int b)
    {
        if (mode == SearchMode.Dijkstra) return 0f;

        float dx = Mathf.Abs(a.x - b.x);
        float dy = Mathf.Abs(a.y - b.y);

        switch (heuristic)
        {
            case HeuristicType.Manhattan:
                return dx + dy;
            case HeuristicType.Euclidean:
                return Mathf.Sqrt(dx * dx + dy * dy);
            default: // Octile: max + (√2 - 1) * min
                return Mathf.Max(dx, dy) + 0.41421356f * Mathf.Min(dx, dy);
        }
    }

    static List<Vector2Int> Retrace(Node end)
    {
        var path = new List<Vector2Int>();
        for (Node n = end; n != null; n = n.parent) path.Add(n.cell);
        path.Reverse();
        return path;
    }
}
