using UnityEngine;

/// Definisi 3 stage (Bagian 2.1 dokumen): panjang 200 / 300 / 400 unit (2x).
/// Medan dibuat dari rumus bukit + ramp sebelum tiap jurang.
public class StageDef
{
    public const int Count = 3;

    public int number;
    public float length;
    public float startX = 2f;

    // Skala ukuran obstacle (x = panjang sepanjang jalan, y = tinggi). 1 = ukuran asli.
    public Vector2 obstacleScale = Vector2.one;

    public float[] pitStart;
    public float[] pitWidth;
    public float rampH;
    public float rampLen;

    public float a1, f1, p1, a2, f2, p2;

    public Vector2[] zones;    // (minX, maxX)
    public int minZ, maxZ;
    public float bigChance;

    public float[] fuelX;
    public float[] obstacleX;

    static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    float Flat(float x)
    {
        float f = 1f;
        for (int i = 0; i < pitStart.Length; i++)
        {
            float a = pitStart[i] - rampLen - 6f;
            float b = pitStart[i] + pitWidth[i] + 3f;
            float d = x < a ? a - x : (x > b ? x - b : 0f);
            f = Mathf.Min(f, Smooth(d / 8f));
        }
        return f;
    }

    /// Tinggi permukaan tanah di posisi x.
    public float Height(float x)
    {
        float blend = Smooth((x - 8f) / 14f) * (1f - Smooth((x - (length - 22f)) / 14f));
        float h = (a1 * Mathf.Sin(x * f1 + p1) + a2 * Mathf.Sin(x * f2 + p2)) * Flat(x) * blend;
        for (int i = 0; i < pitStart.Length; i++)
        {
            float ps = pitStart[i];
            if (x >= ps - rampLen && x <= ps)
                h += rampH * Mathf.Pow((x - (ps - rampLen)) / rampLen, 1.4f);
        }
        return h;
    }

    public bool InPit(float x)
    {
        for (int i = 0; i < pitStart.Length; i++)
            if (x >= pitStart[i] - 0.5f && x <= pitStart[i] + pitWidth[i] + 0.5f) return true;
        return false;
    }

    public static StageDef Get(int n)
    {
        switch (n)
        {
            case 1:
                return new StageDef
                {
                    number = 1, length = 200f,
                    pitStart = new[] { 70f }, pitWidth = new[] { 8f }, rampH = 3f, rampLen = 12f,
                    a1 = 2.0f, f1 = 0.08f, p1 = 0.8f, a2 = 0.9f, f2 = 0.19f, p2 = 1.7f,
                    zones = new[] { new Vector2(18, 26), new Vector2(44, 52), new Vector2(82, 92) },
                    minZ = 5, maxZ = 8, bigChance = 0.15f,
                    obstacleScale = new Vector2(2f, 1.6f),
                    fuelX = new[] { 110f },
                    obstacleX = new[] { 25f, 90f, 140f, 190f },
                };
            case 2:
                return new StageDef
                {
                    number = 2, length = 300f,
                    pitStart = new[] { 62f, 112f }, pitWidth = new[] { 11f, 11f }, rampH = 3.5f, rampLen = 13f,
                    a1 = 2.6f, f1 = 0.085f, p1 = 0.4f, a2 = 1.2f, f2 = 0.20f, p2 = 2.1f,
                    zones = new[] { new Vector2(18, 28), new Vector2(34, 46), new Vector2(76, 92), new Vector2(126, 142) },
                    minZ = 6, maxZ = 9, bigChance = 0.22f,
                    obstacleScale = new Vector2(2.2f, 1.8f),
                    fuelX = new[] { 85f, 235f },
                    obstacleX = new[] { 40f, 105f, 160f, 200f, 265f, 295f },
                };
            default:
                return new StageDef
                {
                    number = 3, length = 400f,
                    pitStart = new[] { 55f, 110f, 160f }, pitWidth = new[] { 14f, 14f, 14f }, rampH = 4f, rampLen = 14f,
                    a1 = 3.2f, f1 = 0.09f, p1 = 1.3f, a2 = 1.3f, f2 = 0.21f, p2 = 0.6f,
                    zones = new[] { new Vector2(24, 38), new Vector2(76, 92), new Vector2(128, 142), new Vector2(180, 192) },
                    minZ = 7, maxZ = 10, bigChance = 0.3f,
                    obstacleScale = new Vector2(2.4f, 2f),
                    fuelX = new[] { 140f, 300f },
                    obstacleX = new[] { 85f, 200f, 250f, 330f, 370f, 395f },
                };
        }
    }
}
