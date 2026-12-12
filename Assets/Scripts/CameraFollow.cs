using UnityEngine;

/// Kamera mengikuti mobil dengan offset ke depan, berhenti di batas START, bisa bergetar.
/// Area terlihat ~18 unit lebar (Bagian 2.1 dokumen).
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance;

    public Transform target;
    public float visibleWidth = 18f;
    public Vector2 offset = new Vector2(3f, 1.8f);
    public float smooth = 7f;
    public float minX = -2f;
    public float maxX = 100f;

    Camera cam;
    Rigidbody2D targetRb;
    float shakeTime, shakeMag;
    Vector3 basePos;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        basePos = transform.position;
    }

    public void SetTarget(Transform t, float minX, float maxX)
    {
        target = t;
        targetRb = t != null ? t.GetComponent<Rigidbody2D>() : null;
        this.minX = minX;
        this.maxX = maxX;
        UpdateSize();
        if (t != null)
        {
            basePos = Desired();
            transform.position = basePos;
        }
    }

    void UpdateSize()
    {
        if (cam == null) return;
        cam.orthographic = true;
        cam.orthographicSize = Mathf.Max(5f, visibleWidth / (2f * cam.aspect));
    }

    Vector3 Desired()
    {
        float look = offset.x;
        if (targetRb != null) look += Mathf.Clamp(targetRb.GetVelocity().x * 0.12f, -1f, 3f);
        float halfW = cam.orthographicSize * cam.aspect;
        float x = Mathf.Clamp(target.position.x + look, minX + halfW, maxX - halfW);
        float y = target.position.y + offset.y;
        return new Vector3(x, y, -10f);
    }

    void LateUpdate()
    {
        UpdateSize();
        if (target == null) return;
        Vector3 d = Desired();
        basePos = Vector3.Lerp(basePos, d, 1f - Mathf.Exp(-smooth * Time.deltaTime));
        Vector3 pos = basePos;
        if (shakeTime > 0f)
        {
            pos += (Vector3)(Random.insideUnitCircle * shakeMag);
            shakeTime -= Time.deltaTime;
        }
        transform.position = pos;
    }

    public void Shake(float magnitude, float duration)
    {
        shakeMag = magnitude;
        shakeTime = duration;
    }
}
