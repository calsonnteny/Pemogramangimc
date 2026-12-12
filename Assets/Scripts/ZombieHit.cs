using UnityEngine;

public enum ZombieType { Biasa, Besar }
public enum ZombieState { Walk, Hit, Dead }

/// Zombie: patroli di zonanya, mati & terpental saat ditabrak mobil, memberi uang acak.
/// Dibuat lewat ZombieHit.Spawn() (tidak perlu prefab).
public class ZombieHit : MonoBehaviour
{
    public ZombieType type = ZombieType.Biasa;
    public ZombieState state = ZombieState.Walk;
    public float zoneMinX, zoneMaxX;

    System.Func<float, float> heightAt;
    SpriteRenderer sr;
    Sprite[] walk, dead;
    float animT, deadT;
    int dir = -1;
    float speed = 0.6f;
    Vector2 vel;

    public static ZombieHit Spawn(ZombieType type, Vector2 pos, float minX, float maxX, System.Func<float, float> h, Transform parent)
    {
        var go = new GameObject(type == ZombieType.Biasa ? "Zombie" : "ZombieBesar");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var z = go.AddComponent<ZombieHit>();
        z.type = type;
        z.zoneMinX = minX;
        z.zoneMaxX = maxX;
        z.heightAt = h;
        z.dir = Random.value < 0.5f ? -1 : 1;
        z.speed = Random.Range(0.4f, 0.9f);
        z.animT = Random.value * 6f;

        int variant = type == ZombieType.Besar ? 3 : (Random.value < 0.5f ? 1 : 2);
        float ppu = type == ZombieType.Besar ? 165f : 200f;
        z.walk = SpriteLibrary.ZombieFrames(variant, "Walk", 6, ppu);
        z.dead = SpriteLibrary.ZombieFrames(variant, "Dead", 8, ppu);

        z.sr = go.AddComponent<SpriteRenderer>();
        z.sr.sharedMaterial = SpriteLibrary.SpriteMat;
        z.sr.sortingOrder = 8;
        z.sr.sprite = z.walk[0];

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        if (type == ZombieType.Besar) { bc.size = new Vector2(1.3f, 2.2f); bc.offset = new Vector2(0f, 1.15f); }
        else { bc.size = new Vector2(1.0f, 1.7f); bc.offset = new Vector2(0f, 0.9f); }
        return z;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (state == ZombieState.Walk)
        {
            var p = transform.position;
            p.x += dir * speed * dt;
            if (p.x < zoneMinX) { p.x = zoneMinX; dir = 1; }
            if (p.x > zoneMaxX) { p.x = zoneMaxX; dir = -1; }
            p.y = heightAt(p.x);
            transform.position = p;
            sr.flipX = dir < 0;
            animT += dt * 7f;
            sr.sprite = walk[((int)animT) % walk.Length];
        }
        else
        {
            // Terpental (ballistic) lalu jatuh ke tanah sambil memainkan animasi Dead
            deadT += dt;
            vel.y -= 26f * dt;
            var p = transform.position + (Vector3)(vel * dt);
            float gy = heightAt(p.x);
            if (p.y <= gy) { p.y = gy; vel.x *= 0.85f; if (vel.y < 0f) vel.y = 0f; }
            transform.position = p;
            int idx = Mathf.Min((int)(deadT * 12f), dead.Length - 1);
            sr.sprite = dead[idx];
            float a = 1f - Mathf.Clamp01((deadT - 0.9f) / 0.5f);
            sr.color = new Color(1f, 1f, 1f, a);
            if (deadT > 1.5f) Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (state != ZombieState.Walk) return;
        var car = CarController.From(other);
        if (car == null) return;

        state = ZombieState.Hit;
        float factor = type == ZombieType.Biasa ? car.zombieSlowFactor : car.zombieSlowFactor - 0.1f;
        Vector2 cv = car.Rb.GetVelocity();
        car.SlowDown(factor);

        int money = RollMoney();
        if (RunManager.Instance != null) RunManager.Instance.AddMoney(money, transform.position + Vector3.up * 1.8f);

        Effects.Burst(transform.position + Vector3.up, new Color(0.55f, 0.08f, 0.08f), 10, cv * 0.3f);
        Effects.Burst(transform.position + Vector3.up, new Color(0.45f, 0.65f, 0.3f), 5, cv * 0.3f);
        Sfx.Play("hit", 0.9f);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.12f, 0.18f);

        state = ZombieState.Dead;
        vel = new Vector2(Mathf.Max(cv.x, 4f) * 0.9f, 6f + Random.value * 3f);
        sr.sortingOrder = 12;
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        if (RunManager.Instance != null) RunManager.Instance.ZombiesHit++;
    }

    /// Kecil +5 (60%), Sedang +10 (30%), Besar +25 (10%)  -> rata-rata 8,5
    public static int RollMoney()
    {
        float r = Random.value;
        if (r < 0.6f) return 5;
        if (r < 0.9f) return 10;
        return 25;
    }

    // --- Senjata (peluru) ---
    // Default 1 = satu tembakan angkur. Tidak mengubah damage tabrakan maupun ekonomi.
    public float bulletHealth = 1f;

    public void HitByBullet(float damage, Vector2 dir)
    {
        if (state != ZombieState.Walk) return;

        bulletHealth -= damage;
        if (bulletHealth > 0f) return;

        state = ZombieState.Dead;
        deadT = 0f;
        vel = new Vector2(dir.x * 2.5f, 4f + Random.value * 2f);
        sr.sortingOrder = 12;

        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        Effects.Burst(transform.position + Vector3.up, new Color(0.8f, 0.15f, 0.1f), 10, vel * 0.4f);
        Sfx.Play("hit", 0.7f);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.08f, 0.12f);
    }
}
