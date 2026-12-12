using UnityEngine;

/// Definisi 3 stage (Bagian 2.1 dokumen): panjang 100 / 150 / 200 unit.
/// Medan dibuat dari rumus bukit + ramp sebelum tiap jurang.
public class StageDef
{
    public const int Count = 3;

    public int number;
    public float length;
    public float startX = 2f;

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
                    number = 1, length = 100f,
                    pitStart = new[] { 70f }, pitWidth = new[] { 8f }, rampH = 3f, rampLen = 12f,
                    a1 = 2.0f, f1 = 0.08f, p1 = 0.8f, a2 = 0.9f, f2 = 0.19f, p2 = 1.7f,
                    zones = new[] { new Vector2(18, 26), new Vector2(44, 52), new Vector2(82, 92) },
                    minZ = 5, maxZ = 8, bigChance = 0.15f,
                    fuelX = new[] { 30f, 55f, 88f },
                    obstacleX = new[] { 14f, 38f, 50f, 96f },
                };
            case 2:
                return new StageDef
                {
                    number = 2, length = 150f,
                    pitStart = new[] { 62f, 112f }, pitWidth = new[] { 11f, 11f }, rampH = 3.5f, rampLen = 13f,
                    a1 = 2.6f, f1 = 0.085f, p1 = 0.4f, a2 = 1.2f, f2 = 0.20f, p2 = 2.1f,
                    zones = new[] { new Vector2(18, 28), new Vector2(34, 46), new Vector2(76, 92), new Vector2(126, 142) },
                    minZ = 6, maxZ = 9, bigChance = 0.22f,
                    fuelX = new[] { 28f, 48f, 76f, 98f, 130f },
                    obstacleX = new[] { 14f, 32f, 50f, 80f, 100f, 146f },
                };
            default:
                return new StageDef
                {
                    number = 3, length = 200f,
                    pitStart = new[] { 55f, 110f, 160f }, pitWidth = new[] { 14f, 14f, 14f }, rampH = 4f, rampLen = 14f,
                    a1 = 3.2f, f1 = 0.09f, p1 = 1.3f, a2 = 1.3f, f2 = 0.21f, p2 = 0.6f,
                    zones = new[] { new Vector2(24, 38), new Vector2(76, 92), new Vector2(128, 142), new Vector2(180, 192) },
                    minZ = 7, maxZ = 10, bigChance = 0.3f,
                    fuelX = new[] { 26f, 46f, 80f, 100f, 130f, 150f, 182f },
                    obstacleX = new[] { 14f, 32f, 84f, 120f, 135f, 190f },
                };
        }
    }
}
