using UnityEngine;

/// Membuat GameManager otomatis di scene apa pun saat Play.
/// Jadi cukup buka scene kosong (SampleScene) lalu tekan Play.
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        if (GameManager.Instance != null) return;
        var go = new GameObject("GameManager");
        go.AddComponent<GameManager>();
    }
}
