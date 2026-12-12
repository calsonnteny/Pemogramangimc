using System.Collections.Generic;
using UnityEngine;

/// Latar belakang kota hancur dengan parallax (dibuat lewat kode, tanpa asset).
public class Background : MonoBehaviour
{
    class Layer
    {
        public Transform t;
        public float factor;
        public float baseY;
    }

    Transform cam;
    Camera camera_;
    Transform sky;
    Transform sun;
    readonly List<Layer> layers = new List<Layer>();

    public static Background Create(Transform parent, Transform cam, float levelLength, int seed)
    {
        var go = new GameObject("Background");
        go.transform.SetParent(parent, false);
        var bg = go.AddComponent<Background>();
        bg.cam = cam;
        bg.camera_ = cam.GetComponent<Camera>();
        bg.Build(levelLength, seed);
        return bg;
    }

    static GameObject Quad(Transform parent, string name, Color c, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteLibrary.White;
        sr.sharedMaterial = SpriteLibrary.SpriteMat;
        sr.color = c;
        sr.sortingOrder = order;
        return go;
    }

    void Build(float length, int seed)
    {
        // Langit gradasi
        var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color top = new Color(0.20f, 0.15f, 0.27f);
        Color mid = new Color(0.78f, 0.36f, 0.30f);
        Color hor = new Color(0.98f, 0.70f, 0.38f);
        for (int y = 0; y < 128; y++)
        {
            float v = y / 127f;
            Color c = v < 0.5f ? Color.Lerp(hor, mid, v * 2f) : Color.Lerp(mid, top, (v - 0.5f) * 2f);
            for (int x = 0; x < 4; x++) tex.SetPixel(x, y, c);
        }
        tex.Apply();
        var skySprite = Sprite.Create(tex, new Rect(0, 0, 4, 128), new Vector2(0.5f, 0.5f), 128f, 0, SpriteMeshType.FullRect);
        var sgo = new GameObject("Sky");
        sgo.transform.SetParent(transform, false);
        var ssr = sgo.AddComponent<SpriteRenderer>();
        ssr.sprite = skySprite;
        ssr.sharedMaterial = SpriteLibrary.SpriteMat;
        ssr.sortingOrder = -100;
        sky = sgo.transform;

        // Matahari
        var sunGo = new GameObject("Sun");
        sunGo.transform.SetParent(transform, false);
        var sunSr = sunGo.AddComponent<SpriteRenderer>();
        sunSr.sprite = SpriteLibrary.Circle;
        sunSr.sharedMaterial = SpriteLibrary.SpriteMat;
        sunSr.color = new Color(1f, 0.82f, 0.5f, 0.9f);
        sunSr.sortingOrder = -99;
        sunGo.transform.localScale = Vector3.one * 5f;
        sun = sunGo.transform;

        // Tiga lapis gedung
        Random.State old = Random.state;
        Random.InitState(seed);
        MakeLayer(length, 0.15f, new Color(0.62f, 0.34f, 0.32f), 4f, 9f, 2.2f, 5f, -90, -2f);
        MakeLayer(length, 0.35f, new Color(0.40f, 0.22f, 0.25f), 3f, 8f, 2.5f, 5.5f, -80, -1.5f);
        MakeLayer(length, 0.60f, new Color(0.24f, 0.14f, 0.17f), 2f, 6f, 2.5f, 6f, -70, -1f);
        Random.state = old;
    }

    void MakeLayer(float length, float f, Color col, float hMin, float hMax, float wMin, float wMax, int order, float baseY)
    {
        var parent = new GameObject("Layer_" + f);
        parent.transform.SetParent(transform, false);
        float x = -25f;
        float end = length * (1f - f) + 40f;
        while (x < end)
        {
            float w = Random.Range(wMin, wMax);
            float h = Random.Range(hMin, hMax);
            var b = Quad(parent.transform, "B", col * Random.Range(0.9f, 1.1f), order);
            b.GetComponent<SpriteRenderer>().color = new Color(col.r * Random.Range(0.9f, 1.1f), col.g * Random.Range(0.9f, 1.1f), col.b * Random.Range(0.9f, 1.1f), 1f);
            b.transform.localPosition = new Vector3(x + w * 0.5f, (h - 40f) * 0.5f, 0f);
            b.transform.localScale = new Vector3(w, h + 40f, 1f);
            // antena / menara kecil di sebagian gedung
            if (Random.value < 0.35f)
            {
                var a = Quad(parent.transform, "A", col, order);
                a.transform.localPosition = new Vector3(x + w * Random.Range(0.3f, 0.7f), h + 0.6f, 0f);
                a.transform.localScale = new Vector3(0.12f, 1.2f, 1f);
            }
            x += w + Random.Range(0f, 1.2f);
        }
        layers.Add(new Layer { t = parent.transform, factor = f, baseY = baseY });
    }

    void LateUpdate()
    {
        if (cam == null) return;
        Vector3 c = cam.position;
        float size = camera_ != null ? camera_.orthographicSize : 5.6f;
        float aspect = camera_ != null ? camera_.aspect : 1.78f;
        float vw = size * 2f * aspect;
        float vh = size * 2f;

        sky.position = new Vector3(c.x, c.y, 0f);
        float spriteW = 4f / 128f;
        sky.localScale = new Vector3(vw * 1.2f / spriteW, vh * 1.2f, 1f);

        sun.position = new Vector3(c.x + vw * 0.22f, c.y + vh * 0.12f, 0f);

        for (int i = 0; i < layers.Count; i++)
        {
            var l = layers[i];
            l.t.position = new Vector3(c.x * l.factor, c.y * l.factor + l.baseY, 0f);
        }
    }
}
