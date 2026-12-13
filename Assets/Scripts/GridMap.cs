using UnityEngine;

/// <summary>
/// 4. Hafta Ödevi (Dağ Yolu) — TODO 1 & TODO 2:
/// Arazi eğiminden hücre maliyeti hesaplayan ızgara (c(s) = 1 + k * (s / s_max)^2)
/// ve Gizmos maliyet ısı haritası (yeşil -> kırmızı, geçilemez siyah).
/// </summary>
public class GridMap : MonoBehaviour
{
    [Header("Izgara Ayarları")]
    public int width = 30;
    public int depth = 30;
    public float cellSize = 2f;
    public Terrain terrain;
    public LayerMask obstacleMask;

    [Header("Eğim Maliyeti (TODO 1)")]
    [Tooltip("En fazla çıkılabilir eğim (derece). Üstü geçilemez (∞).")]
    public float sMax = 35f;
    [Tooltip("Eğim ağırlık katsayısı (Deney 1: 0, 2, 8; Deney 2: 4).")]
    public float k = 4f;

    [Header("Ek Görev (+5): Yokuş Yukarı Pahalı")]
    public bool uphillExtraCost = true;
    public float uphillMultiplier = 1.5f;

    [Header("Görselleştirme (TODO 2)")]
    public bool drawCostHeatmap = true;

    bool[,] walkable;
    float[,] slopes;
    float[,] costs;
    float[,] heights;

    void Awake() => Scan();

    [ContextMenu("Izgarayı Yeniden Tara")]
    public void Scan()
    {
        if (terrain == null) terrain = Terrain.activeTerrain;

        walkable = new bool[width, depth];
        slopes = new float[width, depth];
        costs = new float[width, depth];
        heights = new float[width, depth];

        Vector3 half = new Vector3(cellSize * 0.45f, 1f, cellSize * 0.45f);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                Vector3 center = CellToWorld(new Vector2Int(x, z));
                heights[x, z] = center.y;

                bool blocked = obstacleMask.value != 0 &&
                               Physics.CheckBox(center + Vector3.up, half, Quaternion.identity, obstacleMask);

                float slope = SampleSlope(center);
                slopes[x, z] = slope;

                float c = SlopeCost(slope);
                costs[x, z] = c;
                walkable[x, z] = !blocked && !float.IsInfinity(c);
            }
        }
    }

    /// <summary>
    /// TODO 1: c(s) = 1 + k * (s / s_max)^2 (s <= s_max), aksi halde ∞.
    /// </summary>
    public float SlopeCost(float slopeDeg)
    {
        if (slopeDeg > sMax) return float.PositiveInfinity;
        float ratio = slopeDeg / Mathf.Max(0.01f, sMax);
        return 1f + k * ratio * ratio;
    }

    public float SampleSlope(Vector3 worldPos)
    {
        if (terrain == null) return 0f;
        Vector3 local = worldPos - terrain.GetPosition();
        Vector3 size = terrain.terrainData.size;
        float u = Mathf.Clamp01(local.x / size.x);
        float v = Mathf.Clamp01(local.z / size.z);
        return terrain.terrainData.GetSteepness(u, v);
    }

    public bool InBounds(Vector2Int c) => c.x >= 0 && c.x < width && c.y >= 0 && c.y < depth;

    public bool IsWalkable(Vector2Int c) => InBounds(c) && walkable != null && walkable[c.x, c.y];

    public float Cost(Vector2Int c) => InBounds(c) && costs != null ? costs[c.x, c.y] : float.PositiveInfinity;

    public float SlopeAt(Vector2Int c) => InBounds(c) && slopes != null ? slopes[c.x, c.y] : 0f;

    /// <summary>
    /// İki komşu hücre arası geçiş maliyeti (düz 1, çapraz √2 + isteğe bağlı yokuş yukarı cezası).
    /// </summary>
    public float StepCost(Vector2Int from, Vector2Int to)
    {
        bool diagonal = from.x != to.x && from.y != to.y;
        float distFactor = diagonal ? 1.41421356f : 1f;
        float baseCost = Cost(to);

        if (uphillExtraCost && heights != null && InBounds(from) && InBounds(to))
        {
            float dh = heights[to.x, to.y] - heights[from.x, from.y];
            if (dh > 0.05f)
                baseCost *= 1f + (dh / cellSize) * (uphillMultiplier - 1f);
        }

        return distFactor * baseCost;
    }

    public Vector3 CellToWorld(Vector2Int c)
    {
        Vector3 p = transform.position + new Vector3((c.x + 0.5f) * cellSize, 0f, (c.y + 0.5f) * cellSize);
        if (terrain != null)
            p.y = terrain.transform.position.y + terrain.SampleHeight(p);
        return p;
    }

    public Vector2Int WorldToCell(Vector3 world)
    {
        Vector3 local = world - transform.position;
        int x = Mathf.Clamp(Mathf.FloorToInt(local.x / cellSize), 0, width - 1);
        int z = Mathf.Clamp(Mathf.FloorToInt(local.z / cellSize), 0, depth - 1);
        return new Vector2Int(x, z);
    }

    /// <summary>
    /// TODO 2: Gizmos maliyet ısı haritası (yeşil -> kırmızı, geçilemez siyah).
    /// </summary>
    void OnDrawGizmos()
    {
        if (!drawCostHeatmap || walkable == null) return;

        float maxCost = 1f + Mathf.Max(0.01f, k);
        Vector3 cubeSize = new Vector3(cellSize * 0.9f, 0.08f, cellSize * 0.9f);

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                Vector3 pos = CellToWorld(new Vector2Int(x, z)) + Vector3.up * 0.06f;
                if (!walkable[x, z])
                {
                    Gizmos.color = new Color(0.05f, 0.05f, 0.05f, 0.85f); // geçilemez: siyah
                }
                else
                {
                    float t = Mathf.Clamp01((costs[x, z] - 1f) / Mathf.Max(0.01f, maxCost - 1f));
                    Gizmos.color = Color.Lerp(new Color(0.15f, 0.85f, 0.25f, 0.45f), new Color(0.95f, 0.15f, 0.15f, 0.65f), t);
                }
                Gizmos.DrawCube(pos, cubeSize);
            }
        }
    }
}
