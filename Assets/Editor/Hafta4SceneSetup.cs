#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Hafta4SceneSetup
{
    [MenuItem("Odev/Hafta 4 - Dag Yolu Sahnesini Kur")]
    public static void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        TerrainData td = new TerrainData
        {
            heightmapResolution = 257,
            size = new Vector3(100f, 40f, 100f)
        };
        int res = td.heightmapResolution;
        float[,] heights = new float[res, res];
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float wx = (x / (float)(res - 1)) * 100f;
                float wz = (z / (float)(res - 1)) * 100f;
                float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(30f, 30f));
                float mountain = Mathf.Exp(-(d * d) / 150f) * 0.32f;
                float d2 = Vector2.Distance(new Vector2(wx, wz), new Vector2(30f, 14f));
                float ridge = Mathf.Exp(-(d2 * d2) / 90f) * 0.12f;
                heights[z, x] = Mathf.Clamp01(mountain + ridge);
            }
        }
        td.SetHeights(0, 0, heights);
        AssetDatabase.CreateAsset(td, "Assets/Scenes/Hafta4_TerrainData.asset");

        GameObject terrainObj = Terrain.CreateTerrainGameObject(td);
        terrainObj.name = "DagArazisi";
        Terrain terrain = terrainObj.GetComponent<Terrain>();

        GameObject gridObj = new GameObject("Grid");
        GridMap grid = gridObj.AddComponent<GridMap>();
        grid.width = 30;
        grid.depth = 30;
        grid.cellSize = 2f;
        grid.terrain = terrain;
        grid.sMax = 35f;
        grid.k = 4f;
        grid.uphillExtraCost = false; // Standart Deney 1 & 2 formülü için (Inspector'dan açılabilir)
        grid.Scan();

        GameObject flag = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        flag.name = "HedefBayrak";
        flag.transform.localScale = new Vector3(0.5f, 2.5f, 0.5f);
        flag.transform.position = grid.CellToWorld(new Vector2Int(25, 25)) + Vector3.up * 2.5f;
        SetColor(flag, Color.blue);

        GameObject npc = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        npc.name = "NPC_DagYolu";
        npc.transform.position = grid.CellToWorld(new Vector2Int(4, 4)) + Vector3.up * 0.5f;
        SetColor(npc, Color.red);
        NpcGridChase chase = npc.AddComponent<NpcGridChase>();
        chase.grid = grid;
        chase.target = flag.transform;

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.transform.position = new Vector3(30f, 65f, -5f);
            mainCam.transform.LookAt(new Vector3(30f, 4f, 30f));
        }

        // Gerçek Deney 1 & 2 ölçümlerini çalıştır ve dosyaya yaz
        var sb = new StringBuilder();
        Vector2Int start = new Vector2Int(4, 4);
        Vector2Int goal = new Vector2Int(25, 25);
        var astar = new AStar();

        sb.AppendLine("=== DENEY 1 (Oktil, k = 0, 2, 8) ===");
        foreach (float kv in new[] { 0f, 2f, 8f })
        {
            grid.k = kv;
            grid.Scan();
            astar.mode = AStar.SearchMode.AStar;
            astar.heuristic = AStar.HeuristicType.Octile;
            var p = astar.FindPath(grid, start, goal);
            Measure(grid, p, out float len, out float maxS);
            sb.AppendLine($"k={kv}|Expanded={astar.Expanded}|Cost={astar.LastPathCost:F2}|Len={len:F1}|MaxSlope={maxS:F1}");
        }

        sb.AppendLine("=== DENEY 2 (k = 4, Oktil vs Manhattan) ===");
        grid.k = 4f;
        grid.Scan();
        foreach (var h in new[] { AStar.HeuristicType.Octile, AStar.HeuristicType.Manhattan })
        {
            astar.mode = AStar.SearchMode.AStar;
            astar.heuristic = h;
            var p = astar.FindPath(grid, start, goal);
            Measure(grid, p, out float len, out float maxS);
            sb.AppendLine($"H={h}|Expanded={astar.Expanded}|Cost={astar.LastPathCost:F2}|Len={len:F1}|MaxSlope={maxS:F1}");
        }

        Directory.CreateDirectory("Screenshots");
        File.WriteAllText("Screenshots/results.txt", sb.ToString());

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Hafta4_DagYolu.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Hafta4_DagYolu.unity", true) };
        AssetDatabase.SaveAssets();

        if (mainCam != null)
            CaptureCamera(mainCam, "Screenshots/Hafta4_DagYolu.png", 1280, 720);

        Debug.Log("[BATCH] Hafta 4 sahnesi ve deneyleri tamamlandı:\n" + sb);
    }

    static void Measure(GridMap grid, List<Vector2Int> p, out float len, out float maxS)
    {
        len = 0f; maxS = 0f;
        if (p == null) return;
        for (int i = 0; i < p.Count; i++)
        {
            maxS = Mathf.Max(maxS, grid.SlopeAt(p[i]));
            if (i > 0) len += Vector3.Distance(grid.CellToWorld(p[i - 1]), grid.CellToWorld(p[i]));
        }
    }

    static void SetColor(GameObject go, Color c)
    {
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        r.sharedMaterial = new Material(sh) { color = c };
    }

    static void CaptureCamera(Camera cam, string path, int w, int h)
    {
        RenderTexture rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        cam.Render();
        RenderTexture.active = rt;
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
#endif
