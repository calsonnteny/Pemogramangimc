using System.Collections.Generic;
using UnityEngine;

public class CarAnims
{
    public Sprite[] idle, ride, brake, destroyed;
}

/// Memuat tekstur dari Resources/ZRR dan memotongnya menjadi sprite saat runtime.
/// Juga membuat sprite sederhana (fuel, drum, batu, pagar, dll.) secara prosedural.
public static class SpriteLibrary
{
    static Material mat;
    public static Material SpriteMat
    {
        get
        {
            if (mat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                mat = new Material(sh);
            }
            return mat;
        }
    }

    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
    static readonly Dictionary<string, CarAnims> carCache = new Dictionary<string, CarAnims>();

    // ---------- Pemuat tekstur ----------
    public static Texture2D LoadTex(string path, bool point)
    {
        var t = Resources.Load<Texture2D>("ZRR/" + path);
        if (t == null)
        {
            Debug.LogError("[ZRR] Tekstur tidak ditemukan: Assets/Resources/ZRR/" + path);
            return null;
        }
        t.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }

    // ---------- Mobil ----------
    public static CarAnims Car(CarDef d)
    {
        CarAnims a;
        if (carCache.TryGetValue(d.folder, out a)) return a;
        a = new CarAnims();
        a.ride = CarSheet(d, "Ride");
        // Taxi tidak punya Idle.png -> pakai frame pertama Ride
        a.idle = Resources.Load<Texture2D>("ZRR/Cars/" + d.folder + "/Idle") != null ? CarSheet(d, "Idle") : new[] { a.ride[0] };
        a.brake = CarSheet(d, "Brake");
        a.destroyed = CarSheet(d, "Destroyed");
        carCache[d.folder] = a;
        return a;
    }

    static Sprite[] CarSheet(CarDef d, string name)
    {
        var t = LoadTex("Cars/" + d.folder + "/" + name, true);
        if (t == null) return new[] { White };
        int n = Mathf.Max(1, t.width / d.frame);
        var arr = new Sprite[n];
        for (int i = 0; i < n; i++)
            arr[i] = Sprite.Create(t, new Rect(i * d.frame, 0, d.frame, t.height), new Vector2(0.5f, 0f), d.ppu, 0, SpriteMeshType.FullRect);
        return arr;
    }

    /// Frame mobil yang dipotong rapi (untuk tampilan UI menu & garasi).
    public static Sprite[] CarPreview(CarDef d)
    {
        string key = "prev_" + d.folder;
        Sprite[] arr;
        if (cache.TryGetValue(key, out arr)) return arr;
        var t = LoadTex("Cars/" + d.folder + "/Ride", true);
        if (t == null) return new[] { White };
        int n = Mathf.Max(1, t.width / d.frame);
        arr = new Sprite[n];
        for (int i = 0; i < n; i++)
            arr[i] = Sprite.Create(t, new Rect(i * d.frame + d.contentX0 - 2f, 0, d.contentW + 4f, d.contentH + 2f), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        cache[key] = arr;
        return arr;
    }

    // ---------- Zombie ----------
    public static Sprite[] ZombieFrames(int variant, string anim, int count, float ppu)
    {
        string key = "z" + variant + anim + ppu;
        Sprite[] arr;
        if (cache.TryGetValue(key, out arr)) return arr;
        arr = new Sprite[count];
        for (int i = 1; i <= count; i++)
        {
            var t = LoadTex("Zombies/Zombie" + variant + "/" + anim + i, false);
            arr[i - 1] = t == null ? White : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), ppu, 0, SpriteMeshType.FullRect);
        }
        cache[key] = arr;
        return arr;
    }

    // ---------- Sprite prosedural ----------
    static Texture2D NewTex(int w, int h)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        t.wrapMode = TextureWrapMode.Clamp;
        t.SetPixels32(new Color32[w * h]);
        return t;
    }

    static void Fill(Texture2D t, int x, int y, int w, int h, Color32 c)
    {
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
                if (i >= 0 && j >= 0 && i < t.width && j < t.height) t.SetPixel(i, j, c);
    }

    static Sprite Finish(Texture2D t, float ppu, Vector2 pivot)
    {
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, ppu, 0, SpriteMeshType.FullRect);
    }

    static Sprite white, circle, fuel, barrel, rock, fence, checker;

    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                var t = NewTex(4, 4);
                Fill(t, 0, 0, 4, 4, new Color32(255, 255, 255, 255));
                white = Finish(t, 4f, new Vector2(0.5f, 0.5f));
            }
            return white;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (circle == null)
            {
                int n = 64;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                t.filterMode = FilterMode.Bilinear;
                t.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f - n / 2f) / (n / 2f);
                        float dy = (y + 0.5f - n / 2f) / (n / 2f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((1f - d) * 8f);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                t.Apply();
                circle = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
            }
            return circle;
        }
    }

    public static Sprite Fuel
    {
        get
        {
            if (fuel == null)
            {
                var t = NewTex(14, 16);
                Fill(t, 0, 0, 14, 12, new Color32(70, 12, 12, 255));
                Fill(t, 1, 1, 12, 10, new Color32(205, 40, 32, 255));
                Fill(t, 2, 8, 3, 2, new Color32(240, 110, 90, 255));
                Fill(t, 1, 4, 12, 3, new Color32(245, 200, 40, 255));
                Fill(t, 3, 12, 6, 3, new Color32(70, 12, 12, 255));
                Fill(t, 4, 12, 4, 2, new Color32(0, 0, 0, 0));
                Fill(t, 10, 12, 3, 4, new Color32(150, 150, 155, 255));
                Fill(t, 10, 15, 3, 1, new Color32(80, 80, 85, 255));
                fuel = Finish(t, 16f, new Vector2(0.5f, 0.5f));
            }
            return fuel;
        }
    }

    public static Sprite Barrel
    {
        get
        {
            if (barrel == null)
            {
                var t = NewTex(12, 16);
                Fill(t, 0, 0, 12, 16, new Color32(40, 45, 50, 255));
                Fill(t, 1, 0, 10, 16, new Color32(95, 105, 115, 255));
                Fill(t, 1, 3, 10, 2, new Color32(60, 68, 76, 255));
                Fill(t, 1, 11, 10, 2, new Color32(60, 68, 76, 255));
                Fill(t, 1, 14, 10, 2, new Color32(130, 140, 150, 255));
                Fill(t, 3, 6, 6, 4, new Color32(225, 180, 40, 255));
                Fill(t, 5, 7, 2, 2, new Color32(40, 40, 40, 255));
                barrel = Finish(t, 16f, new Vector2(0.5f, 0f));
            }
            return barrel;
        }
    }

    public static Sprite Rock
    {
        get
        {
            if (rock == null)
            {
                var t = NewTex(16, 12);
                for (int j = 0; j < 12; j++)
                    for (int i = 0; i < 16; i++)
                    {
                        float dx = (i + 0.5f - 8f) / 7.8f;
                        float dy = (j + 0.5f - 5.5f) / 5.8f;
                        float d = dx * dx + dy * dy;
                        if (d > 1f) continue;
                        Color32 c = new Color32(112, 112, 120, 255);
                        if (d > 0.72f) c = new Color32(66, 66, 74, 255);
                        else if (dx < 0f && dy > 0f) c = new Color32(150, 150, 158, 255);
                        t.SetPixel(i, j, c);
                    }
                rock = Finish(t, 16f, new Vector2(0.5f, 0f));
            }
            return rock;
        }
    }

    public static Sprite Fence
    {
        get
        {
            if (fence == null)
            {
                var t = NewTex(16, 12);
                Fill(t, 0, 7, 16, 2, new Color32(150, 108, 60, 255));
                Fill(t, 0, 2, 16, 2, new Color32(150, 108, 60, 255));
                Fill(t, 1, 0, 3, 12, new Color32(112, 76, 42, 255));
                Fill(t, 12, 0, 3, 12, new Color32(112, 76, 42, 255));
                Fill(t, 1, 10, 3, 2, new Color32(140, 100, 56, 255));
                Fill(t, 12, 10, 3, 2, new Color32(140, 100, 56, 255));
                fence = Finish(t, 16f, new Vector2(0.5f, 0f));
            }
            return fence;
        }
    }

    public static Sprite Checker
    {
        get
        {
            if (checker == null)
            {
                var t = NewTex(32, 8);
                for (int j = 0; j < 2; j++)
                    for (int i = 0; i < 8; i++)
                    {
                        bool dark = ((i + j) % 2) == 0;
                        Fill(t, i * 4, j * 4, 4, 4, dark ? new Color32(20, 20, 20, 255) : new Color32(245, 245, 245, 255));
                    }
                checker = Finish(t, 8f, new Vector2(0.5f, 0.5f));
            }
            return checker;
        }
    }
}
