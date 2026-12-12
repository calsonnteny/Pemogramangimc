using System.Collections.Generic;
using UnityEngine;

/// Efek suara sederhana yang dibuat lewat kode (tidak perlu file audio).
/// Mau ganti dengan SFX sendiri? Ubah isi Play() agar memakai AudioClip dari Resources.
public static class Sfx
{
    static AudioSource oneShot, engine;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    const int Rate = 22050;

    public static void Init(GameObject host)
    {
        oneShot = host.AddComponent<AudioSource>();
        oneShot.playOnAwake = false;
        engine = host.AddComponent<AudioSource>();
        engine.playOnAwake = false;
        engine.loop = true;
        engine.volume = 0f;
        engine.clip = EngineClip();
        engine.Play();
    }

    public static void Play(string name, float volume = 1f)
    {
        if (oneShot == null) return;
        AudioClip c;
        if (!clips.TryGetValue(name, out c))
        {
            c = Generate(name);
            clips[name] = c;
        }
        if (c != null) oneShot.PlayOneShot(c, volume);
    }

    public static void SetEngine(bool on, float pitch)
    {
        if (engine == null) return;
        float targetVol = on ? 0.18f : 0f;
        engine.volume = Mathf.MoveTowards(engine.volume, targetVol, Time.unscaledDeltaTime * 2f);
        engine.pitch = Mathf.Lerp(engine.pitch, pitch, Time.unscaledDeltaTime * 6f);
    }

    delegate float Wave(float t, float p);

    static AudioClip Make(string name, float dur, Wave f)
    {
        int len = (int)(Rate * dur);
        var data = new float[len];
        for (int i = 0; i < len; i++)
            data[i] = Mathf.Clamp(f(i / (float)Rate, i / (float)len), -1f, 1f);
        var c = AudioClip.Create(name, len, 1, Rate, false);
        c.SetData(data, 0);
        return c;
    }

    static float Noise() { return Random.value * 2f - 1f; }

    static AudioClip EngineClip()
    {
        // 70 Hz x 0.5 detik = 35 siklus penuh -> loop mulus
        return Make("engine", 0.5f, (t, p) =>
        {
            float w = Mathf.Sin(2f * Mathf.PI * 70f * t) + 0.5f * Mathf.Sin(4f * Mathf.PI * 70f * t) + 0.3f * Mathf.Sin(6f * Mathf.PI * 70f * t);
            return w * 0.35f;
        });
    }

    static AudioClip Generate(string name)
    {
        switch (name)
        {
            case "hit":
                return Make(name, 0.18f, (t, p) => (Noise() * 0.6f + Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.5f) * Mathf.Pow(1f - p, 2f));
            case "thud":
                return Make(name, 0.25f, (t, p) => (Noise() * 0.5f + Mathf.Sin(2f * Mathf.PI * 70f * t) * 0.8f) * Mathf.Pow(1f - p, 2f));
            case "pickup":
                return Make(name, 0.22f, (t, p) => Mathf.Sin(2f * Mathf.PI * (p < 0.5f ? 660f : 990f) * t) * 0.4f * (1f - p));
            case "crash":
                return Make(name, 0.8f, (t, p) => (Noise() * 0.7f + Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.6f) * (1f - p));
            case "win":
                return Make(name, 0.7f, (t, p) =>
                {
                    float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                    int idx = Mathf.Min(3, (int)(t / 0.15f));
                    float local = (t - idx * 0.15f) / 0.15f;
                    float env = idx == 3 ? (1f - p) : (1f - Mathf.Clamp01(local) * 0.5f);
                    return Mathf.Sin(2f * Mathf.PI * notes[idx] * t) * 0.35f * env;
                });
            case "click":
                return Make(name, 0.06f, (t, p) => Mathf.Sin(2f * Mathf.PI * 800f * t) * 0.3f * (1f - p));
            case "buy":
                return Make(name, 0.25f, (t, p) => Mathf.Sin(2f * Mathf.PI * (p < 0.4f ? 520f : 780f) * t) * 0.35f * (1f - p));
            case "deny":
                return Make(name, 0.2f, (t, p) => Mathf.Sin(2f * Mathf.PI * 160f * t) * 0.4f * (1f - p));
        }
        return null;
    }
}
