using UnityEngine;

/// Senjata tempel di mobil: menembak ke depan (transform.right = arah jalan mobil).
/// Peluru dibuat lewat kode (kotak placeholder), tidak butuh prefab/aset.
/// CarController.Build() menambahkan komponen ini otomatis; bisa juga dipasang manual.
public class Weapon : MonoBehaviour
{
    [Header("Target")]
    public CarController car;

    [Header("Tembak")]
    public float fireCooldown = 0.3f;      // detik antar tembakan
    public float muzzleOffset = 1.25f;     // jarak dari pusat mobil ke titik tembak/muzzle (world unit)

    [Header("Peluru")]
    public float bulletSpeed = 34f;
    public float bulletDamage = 1f;        // HP zombie yang diambil per tembakan
    public float bulletMaxDistance = 40f;  // berhenti/hilang setelah jarak ini
    public float bulletLifetime = 3f;      // cadangan: hancur setelah durasi ini
    public float bulletWidth = 0.16f;
    public float bulletHeight = 0.42f;
    public int sortingOrder = 30;
    public Sprite bulletSprite;            // opsional; kosong = kotak procedural
    public Color bulletColor = new Color(1f, 0.95f, 0.65f);

    [Header("Ammo (HUD hanya muncul bila bukan ammo tak terbatas)")]
    public bool unlimitedAmmo = true;
    public int startingAmmo = 12;
    int ammo;
    public int Ammo { get { return unlimitedAmmo ? -1 : ammo; } }
    public bool HasAmmo { get { return unlimitedAmmo || ammo > 0; } }

    [Header("Obstacle")]
    public bool destroyBarrelAndFence = true;

    [Header("Efek")]
    public float muzzleFlashDuration = 0.06f;

    float cooldown;
    bool warned;

    static Sprite procSprite;

    public static Sprite ProceduralSprite
    {
        get
        {
            if (procSprite != null) return procSprite;
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var px = new Color[64];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            // 8 px / PPU 8 = sprite 1x1 world unit, lalu diperkecil/diperbesar lewat localScale
            procSprite = Sprite.Create(tex, new Rect(0f, 0f, 8f, 8f), new Vector2(0.5f, 0.5f), 8f);
            return procSprite;
        }
    }

    void Awake()
    {
        if (car == null) car = GetComponentInParent<CarController>();
        if (car == null && !warned)
        {
            warned = true;
            Debug.LogWarning("[Weapon] CarController tidak ditemukan; senjata tidak bisa menembak.");
        }
        if (!unlimitedAmmo) ammo = startingAmmo;
    }

    void Update()
    {
        if (car == null) return;

        if (cooldown > 0f) cooldown -= Time.deltaTime;
        if (!GameInput.FirePressed) return;
        if (cooldown > 0f) return;
        if (car.State == CarState.Crashed || car.State == CarState.Finished) return;
        if (!HasAmmo) return;

        Fire();
    }

    void Fire()
    {
        if (!unlimitedAmmo) ammo--;

        Vector2 dir = car.transform.right;
        Vector2 origin = (Vector2)car.transform.position + dir * muzzleOffset;

        SpawnBullet(origin, dir);
        Flash(origin, dir);
        cooldown = fireCooldown;
    }

    void SpawnBullet(Vector2 origin, Vector2 dir)
    {
        var go = new GameObject("Bullet");
        go.transform.position = origin;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = bulletSprite != null ? bulletSprite : ProceduralSprite;
        sr.color = bulletColor;
        sr.sortingOrder = sortingOrder;
        go.transform.localScale = new Vector3(bulletWidth, bulletHeight, 1f);

        var b = go.AddComponent<WeaponBullet>();
        b.Init(this, dir, bulletSpeed, bulletDamage, bulletMaxDistance, bulletLifetime);
    }

    void Flash(Vector2 pos, Vector2 dir)
    {
        if (muzzleFlashDuration <= 0f) return;

        var go = new GameObject("MuzzleFlash");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ProceduralSprite;
        sr.color = new Color(1f, 0.85f, 0.45f, 1f);
        sr.sortingOrder = sortingOrder + 10;
        go.transform.localScale = Vector3.one * 1.4f;
        Destroy(go, muzzleFlashDuration + 0.1f); // jaring pengaman kalau coroutine berhenti
        StartCoroutine(FlashRoutine(go, muzzleFlashDuration));
    }

    System.Collections.IEnumerator FlashRoutine(GameObject go, float duration)
    {
        var sr = go.GetComponent<SpriteRenderer>();
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            sr.color = new Color(1f, 0.9f, 0.5f, 1f - k);
            go.transform.localScale = Vector3.one * Mathf.Lerp(1.8f, 0.6f, k);
            yield return null;
        }
        Destroy(go);
    }

    // HUD mini: hanya untuk ammo terbatas. Tak perlu bergantung pada HUD yang sudah ada.
    GUIStyle hudStyle;

    void OnGUI()
    {
        if (unlimitedAmmo) return;
        if (hudStyle == null)
        {
            hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            hudStyle.normal.textColor = Color.white;
        }
        string txt = ammo > 0 ? $"Ammo: {ammo}" : "Ammo: 0";
        GUI.Label(new Rect(12f, 12f, 320f, 28f), txt, hudStyle);
    }

    public static bool IsCar(Collider2D col)
    {
        if (col == null) return false;
        if (CarController.From(col) != null) return true;
        return col.GetComponentInParent<CarController>() != null;
    }

    /// Rock/Batu dianggap keras: peluru berhenti, tidak dihancurkan.
    public static bool IsRock(Collider2D col)
    {
        if (col == null) return false;
        var go = col.gameObject;
        if (go.CompareTag("Rock") || go.CompareTag("Batu")) return true;

        string name = Names(go);
        if (Contains(name, "Rock") || Contains(name, "Batu") ||
            Contains(name, "Stone") || Contains(name, "Boulder")) return true;

        string layer = LayerMask.LayerToName(go.layer);
        if (Contains(layer, "Rock") || Contains(layer, "Batu")) return true;

        foreach (var mb in go.GetComponents<MonoBehaviour>())
        {
            string tn = mb.GetType().Name;
            if (Contains(tn, "Rock") || Contains(tn, "Batu")) return true;
        }
        return false;
    }

    /// Barrels/fence bisa dihancurkan; ground/rock tidak.
    public static bool IsBreakableObstacle(Collider2D col)
    {
        if (col == null) return false;
        var go = col.gameObject;
        if (IsRock(col)) return false;
        if (IsCar(col)) return false;
        if (col.GetComponent<ZombieHit>() != null) return false;

        string name = Names(go);
        if (Contains(name, "Ground") || Contains(name, "Lantai") || Contains(name, "Floor") ||
            Contains(name, "Road") || Contains(name, "Jalan") || Contains(name, "Dasar") ||
            Contains(name, "Rock") || Contains(name, "Batu"))
            return false;

        bool barrel = Contains(name, "Barrel") || Contains(name, "Tong");
        bool fence = Contains(name, "Fence") || Contains(name, "Pagar");
        if (barrel || fence) return true;

        // Fallback: script yang menyebut sendiri breakable/barrel/fence
        foreach (var mb in go.GetComponents<MonoBehaviour>())
        {
            string tn = mb.GetType().Name;
            if (Contains(tn, "Breakable") || Contains(tn, "Fence") || Contains(tn, "Barrel"))
                return true;
        }
        return false;
    }

    static string Names(GameObject go)
    {
        string s = go.name;
        var p = go.transform.parent;
        int guard = 0;
        while (p != null && guard++ < 4)
        {
            s += "/" + p.name;
            p = p.parent;
        }
        return s;
    }

    static bool Contains(string s, string key)
    {
        return !string.IsNullOrEmpty(s) && s.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

/// Logika peluru: jalan lurus lewat raycast (tidak butuh Rigidbody/colider sendiri),
/// deteksi zombie (trigger), rock (berhenti), barrel/fence (dibakar/dihancurkan).
class WeaponBullet : MonoBehaviour
{
    Weapon owner;
    Vector2 dir;
    float speed, damage, maxDistance, life, travelled;
    bool done;

    public void Init(Weapon o, Vector2 d, float s, float dmg, float maxDist, float lifetime)
    {
        owner = o;
        dir = d.normalized;
        speed = s;
        damage = dmg;
        maxDistance = maxDist;
        life = lifetime;
    }

    void FixedUpdate()
    {
        if (done) return;

        float dt = Time.fixedDeltaTime;
        life -= dt;
        travelled += speed * dt;

        if (life <= 0f || travelled >= maxDistance)
        {
            done = true;
            Destroy(gameObject);
            return;
        }

        float step = speed * dt;
        Vector2 from = transform.position;
        float remaining = step;

        while (remaining > 0.0001f)
        {
            var hit = Physics2D.Raycast(from, dir, remaining, ~0);
            if (hit.collider == null) break;

            if (Weapon.IsCar(hit.collider))
            {
                float d = Vector2.Distance(from, hit.point);
                // Muncul di dalam body mobil: jangan tembus mobil.
                if (d < 0.03f) { done = true; Destroy(gameObject); return; }
                from = hit.point + dir * 0.02f;
                remaining -= d + 0.02f;
                continue;
            }

            var z = hit.collider.GetComponent<ZombieHit>();
            if (z != null)
            {
                z.HitByBullet(damage, dir);
                done = true;
                Destroy(gameObject);
                return;
            }

            if (Weapon.IsRock(hit.collider))
            {
                done = true;
                Destroy(gameObject);
                return;
            }

            if (owner != null && owner.destroyBarrelAndFence && Weapon.IsBreakableObstacle(hit.collider))
            {
                Effects.Burst(hit.point, new Color(0.9f, 0.7f, 0.3f), 8, dir * 3f);
                Destroy(hit.collider.gameObject);
                done = true;
                Destroy(gameObject);
                return;
            }

            // Ground/objek lain: peluru berhenti, tidak merusak.
            done = true;
            Destroy(gameObject);
            return;
        }

        var p = transform.position;
        p.x = from.x + dir.x * remaining;
        p.y = from.y + dir.y * remaining;
        transform.position = p;
    }
}