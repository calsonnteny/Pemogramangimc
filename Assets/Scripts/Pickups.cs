using UnityEngine;

public enum FuelPickupState { Available, Collected }
public enum ObstacleState { Intact, Destroyed }
public enum ObstacleKind { Rock, Barrel, Fence }

/// Jerigen bahan bakar: +25 fuel.
public class FuelPickup : MonoBehaviour
{
    public float amount = 25f;
    public FuelPickupState state = FuelPickupState.Available;
    Vector3 basePos;
    float phase;

    public static FuelPickup Spawn(Transform parent, Vector2 pos)
    {
        var go = new GameObject("FuelPickup");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 1.1f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteLibrary.Fuel;
        sr.sharedMaterial = SpriteLibrary.SpriteMat;
        sr.sortingOrder = 6;
        var cc = go.AddComponent<CircleCollider2D>();
        cc.isTrigger = true;
        cc.radius = 0.7f;
        var fp = go.AddComponent<FuelPickup>();
        fp.basePos = go.transform.position;
        fp.phase = Random.value * 6f;
        return fp;
    }

    void Update()
    {
        transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 3f + phase) * 0.12f;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (state != FuelPickupState.Available) return;
        var car = CarController.From(other);
        if (car == null) return;
        car.Fuel.Add(amount);
        state = FuelPickupState.Collected;
        Sfx.Play("pickup");
        FloatingText.Spawn(transform.position + Vector3.up * 0.8f, "+" + (int)amount + " FUEL", new Color(1f, 0.75f, 0.2f));
        Effects.Burst(transform.position, new Color(1f, 0.75f, 0.2f), 8, Vector2.zero, 3f, 0.1f);
        Destroy(gameObject);
    }
}

/// Batu / drum / pagar: damage 10 + sedikit memperlambat.
public class Obstacle : MonoBehaviour
{
    public float damage = 10f;
    public ObstacleState state = ObstacleState.Intact;

    public static Obstacle Spawn(Transform parent, ObstacleKind kind, Vector2 pos)
    {
        var go = new GameObject("Obstacle_" + kind);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = SpriteLibrary.SpriteMat;
        sr.sortingOrder = 6;
        var bc = go.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        switch (kind)
        {
            case ObstacleKind.Rock:
                sr.sprite = SpriteLibrary.Rock;
                go.transform.localScale = Vector3.one * 1.5f;
                // Collider mengikuti batas sprite Rock (16x12 px @ 16 ppu = 1.0 x 0.75,
                // pivot bottom-center). Versi lama 0.9 x 0.6 lebih kecil dari batu tampak.
                bc.size = new Vector2(1f, 0.75f); bc.offset = new Vector2(0f, 0.375f);
                break;
            case ObstacleKind.Barrel:
                sr.sprite = SpriteLibrary.Barrel;
                go.transform.localScale = Vector3.one * 1.3f;
                bc.size = new Vector2(0.7f, 0.9f); bc.offset = new Vector2(0f, 0.5f);
                break;
            default:
                sr.sprite = SpriteLibrary.Fence;
                go.transform.localScale = Vector3.one * 2f;
                bc.size = new Vector2(0.9f, 0.6f); bc.offset = new Vector2(0f, 0.35f);
                break;
        }
        return go.AddComponent<Obstacle>();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (state != ObstacleState.Intact) return;
        var car = CarController.From(other);
        if (car == null) return;
        state = ObstacleState.Destroyed;
        car.Health.TakeDamage(damage);
        car.SlowDown(0.92f);
        Sfx.Play("thud");
        Effects.Burst(transform.position + Vector3.up * 0.5f, new Color(0.55f, 0.5f, 0.45f), 9, car.Rb.GetVelocity() * 0.4f);
        FloatingText.Spawn(transform.position + Vector3.up * 1.4f, "-" + (int)damage + " HP", new Color(1f, 0.3f, 0.3f));
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.2f, 0.25f);
        Destroy(gameObject);
    }
}

/// Garis FINISH.
public class FinishLine : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (CarController.From(other) != null && RunManager.Instance != null)
            RunManager.Instance.Win();
    }
}
