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

    // Ekonomi bensin per stage: kapasitas tank (dan isi awal) saat stage dimulai,
    // dan konsumsi per detik saat gas penuh (boost = 1.5x).
    public float startFuel = 50f;
    public float fuelConsumptionRate = 5f;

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
                    pitStart = new[] { 55f, 125f, 175f }, pitWidth = new[] { 8f, 8f, 8f }, rampH = 3f, rampLen = 12f,
                    a1 = 2.0f, f1 = 0.08f, p1 = 0.8f, a2 = 0.9f, f2 = 0.19f, p2 = 1.7f,
                    zones = new[] { new Vector2(14, 22), new Vector2(40, 50), new Vector2(75, 86), new Vector2(100, 115), new Vector2(145, 160), new Vector2(192, 199) },
                    minZ = 5, maxZ = 8, bigChance = 0.15f,
                    obstacleScale = new Vector2(2f, 1.6f),
                    startFuel = 55f, fuelConsumptionRate = 5f,
                    fuelX = new[] { 110f },
                    obstacleX = new[] { 25f, 90f, 140f, 190f },
                };
            case 2:
                return new StageDef
                {
                    number = 2, length = 300f,
                    pitStart = new[] { 45f, 120f, 175f, 250f }, pitWidth = new[] { 11f, 11f, 11f, 11f }, rampH = 3.5f, rampLen = 13f,
                    a1 = 2.6f, f1 = 0.085f, p1 = 0.4f, a2 = 1.2f, f2 = 0.20f, p2 = 2.1f,
                    zones = new[] { new Vector2(15, 25), new Vector2(30, 38), new Vector2(70, 85), new Vector2(95, 102), new Vector2(140, 156), new Vector2(205, 215), new Vector2(230, 245), new Vector2(275, 290) },
                    minZ = 6, maxZ = 9, bigChance = 0.22f,
                    obstacleScale = new Vector2(2.2f, 1.8f),
                    startFuel = 75f, fuelConsumptionRate = 5f,
                    fuelX = new[] { 85f, 235f },
                    obstacleX = new[] { 40f, 105f, 160f, 200f, 265f, 295f },
                };
            default:
                return new StageDef
                {
                    number = 3, length = 400f,
                    pitStart = new[] { 45f, 105f, 165f, 215f, 265f, 345f }, pitWidth = new[] { 14f, 14f, 14f, 14f, 14f, 14f }, rampH = 4f, rampLen = 14f,
                    a1 = 3.2f, f1 = 0.09f, p1 = 1.3f, a2 = 1.3f, f2 = 0.21f, p2 = 0.6f,
                    zones = new[] { new Vector2(15, 28), new Vector2(65, 82), new Vector2(90, 100), new Vector2(125, 145), new Vector2(185, 195), new Vector2(235, 245), new Vector2(290, 305), new Vector2(315, 325), new Vector2(375, 390) },
                    minZ = 7, maxZ = 10, bigChance = 0.3f,
                    obstacleScale = new Vector2(2.4f, 2f),
                    startFuel = 125f, fuelConsumptionRate = 5.5f,
                    fuelX = new[] { 140f, 300f },
                    obstacleX = new[] { 85f, 200f, 250f, 330f, 370f, 395f },
                };
        }
    }
}
