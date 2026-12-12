using System.Collections.Generic;
using UnityEngine;

public class LevelInfo
{
    public System.Func<float, float> HeightAt;
    public float StartX;
    public float FinishX;
    public float RightLimit;
}

/// Membangun satu stage secara prosedural: medan, jurang, tanda START/FINISH,
/// fuel, obstacle, background, dan zombie.
public static class LevelBuilder
{
    public static LevelInfo Build(StageDef s, Transform root, Transform cam)
    {
        var info = new LevelInfo
        {
            HeightAt = s.Height,
            StartX = s.startX,
            FinishX = s.length,
            RightLimit = s.length + 28f,
        };

        BuildTerrain(s, root, info.RightLimit);
        BuildWalls(root, info.RightLimit);
        Background.Create(root, cam, s.length, 1000 + s.number);
        BuildSigns(s, root);
        BuildFinish(s, root);

        foreach (float fx in s.fuelX)
            FuelPickup.Spawn(root, new Vector2(fx, s.Height(fx) + 1.0f));

        for (int i = 0; i < s.obstacleX.Length; i++)
        {
            float ox = s.obstacleX[i];
            if (s.InPit(ox)) continue;
            var ob = Obstacle.Spawn(root, (ObstacleKind)(i % 3), new Vector2(ox, s.Height(ox)));
            ob.transform.localScale = new Vector3(
                ob.transform.localScale.x * s.obstacleScale.x,
                ob.transform.localScale.y * s.obstacleScale.y,
                1f);
        }

        var zs = root.gameObject.AddComponent<ZombieSpawner>();
        zs.Spawn(s, root, s.Height);
        return info;
    }

    // ---------- Medan ----------
    static void BuildTerrain(StageDef s, Transform root, float xEnd)
    {
        float a = -14f;
        for (int i = 0; i < s.pitStart.Length; i++)
        {
            BuildSegment(s, root, a, s.pitStart[i]);
            a = s.pitStart[i] + s.pitWidth[i];
        }
        BuildSegment(s, root, a, xEnd);
    }

    static void BuildSegment(StageDef s, Transform root, float a, float b)
    {
        int n = Mathf.Max(2, Mathf.CeilToInt((b - a) / 0.5f));
        var pts = new Vector2[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float x = Mathf.Lerp(a, b, i / (float)n);
            pts[i] = new Vector2(x, s.Height(x));
        }

        var go = new GameObject("Terrain");
        go.transform.SetParent(root, false);

        // Collider: tepi atas + dinding vertikal di ujung (untuk jurang)
        var cp = new Vector2[n + 3];
        cp[0] = new Vector2(a, -40f);
        for (int i = 0; i <= n; i++) cp[i + 1] = pts[i];
        cp[n + 2] = new Vector2(b, -40f);
        var ec = go.AddComponent<EdgeCollider2D>();
        ec.points = cp;
        ec.sharedMaterial = new PhysicsMaterial2D("Ground") { friction = 1f, bounciness = 0f };

        // Mesh (vertex color): garis atas terang, tanah, lalu gelap ke bawah
        var verts = new Vector3[(n + 1) * 3];
        var cols = new Color[(n + 1) * 3];
        var tris = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float x = pts[i].x, y = pts[i].y;
            float nz = 0.9f + 0.2f * Mathf.PerlinNoise(x * 0.35f, 0.5f);
            verts[i * 3] = new Vector3(x, y, 0f);
            verts[i * 3 + 1] = new Vector3(x, y - 0.7f, 0f);
            verts[i * 3 + 2] = new Vector3(x, -40f, 0f);
            cols[i * 3] = new Color(0.66f * nz, 0.50f * nz, 0.32f * nz, 1f);
            cols[i * 3 + 1] = new Color(0.42f * nz, 0.30f * nz, 0.21f * nz, 1f);
            cols[i * 3 + 2] = new Color(0.10f, 0.08f, 0.08f, 1f);
        }
        for (int i = 0; i < n; i++)
        {
            int a0 = i * 3, b0 = (i + 1) * 3;
            tris.Add(a0); tris.Add(b0); tris.Add(a0 + 1);
            tris.Add(b0); tris.Add(b0 + 1); tris.Add(a0 + 1);
            tris.Add(a0 + 1); tris.Add(b0 + 1); tris.Add(a0 + 2);
            tris.Add(b0 + 1); tris.Add(b0 + 2); tris.Add(a0 + 2);
        }
        var mesh = new Mesh();
        mesh.vertices = verts;
        mesh.colors = cols;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = SpriteLibrary.SpriteMat;
        mr.sortingOrder = 2;
    }

    static void BuildWalls(Transform root, float xEnd)
    {
        var l = new GameObject("WallStart");
        l.transform.SetParent(root, false);
        l.transform.position = new Vector3(-0.5f, 10f, 0f);
        l.AddComponent<BoxCollider2D>().size = new Vector2(1f, 90f);

        var r = new GameObject("WallEnd");
        r.transform.SetParent(root, false);
        r.transform.position = new Vector3(xEnd + 0.5f, 10f, 0f);
        r.AddComponent<BoxCollider2D>().size = new Vector2(1f, 90f);
    }

    // ---------- Dekorasi ----------
    static GameObject Quad(Transform parent, string name, Vector3 pos, Vector2 size, Color c, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteLibrary.White;
        sr.sharedMaterial = SpriteLibrary.SpriteMat;
        sr.color = c;
        sr.sortingOrder = order;
        return go;
    }

    static void WorldLabel(Transform parent, string text, Vector3 pos, float charSize, Color c, int order)
    {
        var go = new GameObject("Label_" + text);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var tm = go.AddComponent<TextMesh>();
        tm.font = UIKit.Font;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = c;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = tm.font.material;
        mr.sortingOrder = order;
    }

    static void BuildSigns(StageDef s, Transform root)
    {
        float h = s.Height(1.3f);
        Quad(root, "StartPole", new Vector3(1.3f, h + 1f, 0f), new Vector2(0.16f, 2f), new Color(0.3f, 0.3f, 0.32f), 4);
        Quad(root, "StartBoard", new Vector3(1.3f, h + 2.3f, 0f), new Vector2(2.6f, 0.95f), new Color(0.18f, 0.62f, 0.28f), 4);
        WorldLabel(root, "START", new Vector3(1.3f, h + 2.3f, 0f), 0.09f, Color.white, 5);

        // Penanda jarak tiap 20 unit
        for (float x = 20f; x < s.length - 5f; x += 20f)
        {
            if (s.InPit(x) || s.InPit(x - 2f) || s.InPit(x + 2f)) continue;
            float gy = s.Height(x);
            Quad(root, "MarkerPole", new Vector3(x, gy + 0.45f, 0f), new Vector2(0.08f, 0.9f), new Color(0.35f, 0.3f, 0.3f), 3);
            Quad(root, "MarkerBoard", new Vector3(x, gy + 1.05f, 0f), new Vector2(1.5f, 0.55f), new Color(0.9f, 0.85f, 0.7f), 3);
            WorldLabel(root, ((int)x) + "m", new Vector3(x, gy + 1.05f, 0f), 0.05f, new Color(0.15f, 0.1f, 0.1f), 4);
        }
    }

    static void BuildFinish(StageDef s, Transform root)
    {
        float x = s.length;
        float h = s.Height(x);
        Quad(root, "FinishPoleL", new Vector3(x - 2.6f, h + 3f, 0f), new Vector2(0.25f, 6f), new Color(0.85f, 0.85f, 0.85f), 4);
        Quad(root, "FinishPoleR", new Vector3(x + 2.6f, h + 3f, 0f), new Vector2(0.25f, 6f), new Color(0.85f, 0.85f, 0.85f), 4);

        var banner = new GameObject("FinishBanner");
        banner.transform.SetParent(root, false);
        banner.transform.position = new Vector3(x, h + 6.2f, 0f);
        banner.transform.localScale = new Vector3(1.3f, 1.3f, 1f);
        var sr = banner.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteLibrary.Checker;
        sr.sharedMaterial = SpriteLibrary.SpriteMat;
        sr.sortingOrder = 4;
        WorldLabel(root, "FINISH", new Vector3(x, h + 7.4f, 0f), 0.14f, Color.white, 5);

        // Garis di tanah
        Quad(root, "FinishStripe", new Vector3(x, h + 0.05f, 0f), new Vector2(0.5f, 0.12f), Color.white, 3);

        var trig = new GameObject("FinishTrigger");
        trig.transform.SetParent(root, false);
        trig.transform.position = new Vector3(x, h + 8f, 0f);
        var bc = trig.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(1f, 30f);
        trig.AddComponent<FinishLine>();
    }
}
