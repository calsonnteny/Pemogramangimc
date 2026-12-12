using UnityEngine;

/// Teks melayang di dunia (+uang, +fuel, dsb).
public class FloatingText : MonoBehaviour
{
    TextMesh tm;
    Color col;
    float t;
    const float Life = 1f;

    public static void Spawn(Vector3 pos, string text, Color c, float size = 1f)
    {
        var go = new GameObject("FloatText");
        go.transform.position = pos;
        var tm = go.AddComponent<TextMesh>();
        tm.font = UIKit.Font;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = 0.07f * size;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = c;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = tm.font.material;
        mr.sortingOrder = 50;
        var ft = go.AddComponent<FloatingText>();
        ft.tm = tm;
        ft.col = c;
    }

    void Update()
    {
        t += Time.deltaTime;
        transform.position += Vector3.up * 1.6f * Time.deltaTime;
        var c = col;
        c.a = 1f - Mathf.Clamp01((t - 0.5f) / 0.5f);
        tm.color = c;
        if (t >= Life) Destroy(gameObject);
    }
}

/// Serpihan kecil (darah, puing, ledakan).
public class Debris : MonoBehaviour
{
    public Vector2 vel;
    public float life = 1f;
    public float spin;
    SpriteRenderer sr;
    float t;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        vel.y -= 22f * dt;
        transform.position += (Vector3)(vel * dt);
        transform.Rotate(0f, 0f, spin * dt);
        if (sr != null)
        {
            var c = sr.color;
            c.a = 1f - Mathf.Clamp01((t - life * 0.6f) / (life * 0.4f));
            sr.color = c;
        }
        if (t >= life) Destroy(gameObject);
    }
}

public static class Effects
{
    public static void Burst(Vector3 pos, Color c, int n, Vector2 baseVel, float spread = 5f, float size = 0.14f)
    {
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Debris");
            go.transform.position = pos + (Vector3)(Random.insideUnitCircle * 0.2f);
            float s = size * Random.Range(0.6f, 1.5f);
            go.transform.localScale = new Vector3(s, s, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteLibrary.White;
            sr.sharedMaterial = SpriteLibrary.SpriteMat;
            sr.color = Color.Lerp(c, Color.white, Random.Range(0f, 0.25f));
            sr.sortingOrder = 30;
            var d = go.AddComponent<Debris>();
            d.vel = baseVel + new Vector2(Random.Range(-spread, spread), Random.Range(1f, spread * 1.4f));
            d.life = Random.Range(0.6f, 1.1f);
            d.spin = Random.Range(-540f, 540f);
        }
    }
}
