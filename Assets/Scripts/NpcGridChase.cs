using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 4. Hafta Ödevi (Dağ Yolu) — TODO 4:
/// Eğime göre hızını ayarlayan (speed / hücre maliyeti) A* ajanı ve otomatik Deney 1 & 2 aracı.
/// </summary>
public class NpcGridChase : MonoBehaviour
{
    [Header("Sahne")]
    public GridMap grid;
    public Transform target;

    [Header("Hareket ve Arama")]
    public float baseSpeed = 6f;
    public float hover = 0.5f;
    public float repathInterval = 1.0f;
    public AStar.SearchMode mode = AStar.SearchMode.AStar;
    public AStar.HeuristicType heuristic = AStar.HeuristicType.Octile;
    public float weight = 1f;
    public bool smoothPath = false;

    readonly AStar search = new();
    List<Vector2Int> path;
    int index;
    float timer;

    void Start() => Repath();

    void Update()
    {
        if (grid == null || target == null) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            Repath();
            timer = repathInterval;
        }

        if (path == null || index >= path.Count) return;

        // TODO 4: Eğime göre hız: speed / hücrenin maliyeti
        Vector2Int currentCell = grid.WorldToCell(transform.position);
        float cellCost = Mathf.Max(1f, grid.Cost(currentCell));
        float effectiveSpeed = baseSpeed / cellCost;

        Vector3 next = grid.CellToWorld(path[index]) + Vector3.up * hover;
        transform.position = Vector3.MoveTowards(transform.position, next, effectiveSpeed * Time.deltaTime);

        if ((transform.position - next).sqrMagnitude < 0.04f)
            index++;
    }

    [ContextMenu("Yolu Yeniden Bul")]
    public void Repath()
    {
        if (grid == null || target == null) return;

        search.mode = mode;
        search.heuristic = heuristic;
        search.weight = weight;

        Vector2Int start = grid.WorldToCell(transform.position);
        Vector2Int goal = grid.WorldToCell(target.position);

        path = search.FindPath(grid, start, goal);
        if (smoothPath && path != null)
            path = AStar.SmoothPath(grid, path);

        index = (path != null && path.Count > 1) ? 1 : 0;

        if (path != null)
        {
            MeasurePath(path, out float worldLen, out float maxSlope);
            Debug.Log($"[{mode} | {heuristic} | k={grid.k}] Genişletilen: {search.Expanded}, Adım: {path.Count - 1}, " +
                      $"Maliyet: {search.LastPathCost:F2}, Uzunluk: {worldLen:F1} m, En Büyük Eğim: {maxSlope:F1}°");
        }
        else
        {
            Debug.LogWarning("Yol bulunamadı!");
        }
    }

    [ContextMenu("Deney 1 ve 2 Çalıştır (Console Tablosu)")]
    public void RunExperiments()
    {
        if (grid == null || target == null) return;

        Vector2Int start = grid.WorldToCell(transform.position);
        Vector2Int goal = grid.WorldToCell(target.position);
        float origK = grid.k;

        Debug.Log("=== DENEY 1 (Oktil Sezgisel, k = 0, 2, 8) ===");
        foreach (float kv in new[] { 0f, 2f, 8f })
        {
            grid.k = kv;
            grid.Scan();
            search.mode = AStar.SearchMode.AStar;
            search.heuristic = AStar.HeuristicType.Octile;
            var p = search.FindPath(grid, start, goal);
            MeasurePath(p, out float len, out float maxS);
            Debug.Log($"k={kv} | Genişletilen={search.Expanded} | Maliyet={search.LastPathCost:F2} | Uzunluk={len:F1} m | Maks Eğim={maxS:F1}°");
        }

        Debug.Log("=== DENEY 2 (k = 4, Oktil vs Manhattan) ===");
        grid.k = 4f;
        grid.Scan();
        foreach (var hType in new[] { AStar.HeuristicType.Octile, AStar.HeuristicType.Manhattan })
        {
            search.mode = AStar.SearchMode.AStar;
            search.heuristic = hType;
            var p = search.FindPath(grid, start, goal);
            MeasurePath(p, out float len, out float maxS);
            Debug.Log($"Sezgisel={hType} | Genişletilen={search.Expanded} | Maliyet={search.LastPathCost:F2} | Uzunluk={len:F1} m | Maks Eğim={maxS:F1}°");
        }

        grid.k = origK;
        grid.Scan();
    }

    void MeasurePath(List<Vector2Int> p, out float lengthMeters, out float maxSlopeDeg)
    {
        lengthMeters = 0f;
        maxSlopeDeg = 0f;
        if (p == null || p.Count == 0) return;

        for (int i = 0; i < p.Count; i++)
        {
            maxSlopeDeg = Mathf.Max(maxSlopeDeg, grid.SlopeAt(p[i]));
            if (i > 0)
                lengthMeters += Vector3.Distance(grid.CellToWorld(p[i - 1]), grid.CellToWorld(p[i]));
        }
    }

    void OnDrawGizmos()
    {
        if (grid == null || path == null || path.Count < 2) return;

        Gizmos.color = new Color(1f, 0.55f, 0f, 1f); // Turuncu yol çizgisi
        for (int i = 0; i < path.Count - 1; i++)
        {
            Vector3 a = grid.CellToWorld(path[i]) + Vector3.up * 0.35f;
            Vector3 b = grid.CellToWorld(path[i + 1]) + Vector3.up * 0.35f;
            Gizmos.DrawLine(a, b);
        }
    }
}
