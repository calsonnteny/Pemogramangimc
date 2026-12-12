using UnityEngine;

public enum UpgradeType { Engine, Gearbox, FuelTank, Boost, Armor, Tires }

/// ScriptableObject berisi parameter & harga upgrade (Bagian 4 dokumen).
/// Dibuat otomatis dengan nilai default; atau buat aset sendiri:
/// Assets > Create > ZombieRoadRush > UpgradeData lalu taruh di Resources/ZRR/UpgradeData.asset
[CreateAssetMenu(menuName = "ZombieRoadRush/UpgradeData")]
public class UpgradeData : ScriptableObject
{
    public const int MaxLevel = 5;

    // Biaya level 1->2, 2->3, 3->4, 4->5
    public int[] costs = { 50, 100, 200, 400 };

    public float[] engine = { 1500f, 1700f, 1900f, 2100f, 2300f };     // motorForce
    public float[] gearbox = { 20f, 22f, 24f, 26f, 28f };              // maxSpeed
    public float[] fuelTank = { 100f, 125f, 150f, 175f, 200f };        // maxFuel
    public float[] boost = { 1.5f, 1.6f, 1.7f, 1.8f, 2.0f };           // boostPower
    public float[] armor = { 0.9f, 0.92f, 0.94f, 0.96f, 0.98f };       // zombieSlowFactor (besar = nilai - 0.1)
    public float[] tires = { 5f, 6f, 7f, 8f, 9f };                     // airTorque

    static UpgradeData inst;
    public static UpgradeData Instance
    {
        get
        {
            if (inst == null)
            {
                inst = Resources.Load<UpgradeData>("ZRR/UpgradeData");
                if (inst == null) inst = CreateInstance<UpgradeData>();
            }
            return inst;
        }
    }

    public float[] Table(UpgradeType t)
    {
        switch (t)
        {
            case UpgradeType.Engine: return engine;
            case UpgradeType.Gearbox: return gearbox;
            case UpgradeType.FuelTank: return fuelTank;
            case UpgradeType.Boost: return boost;
            case UpgradeType.Armor: return armor;
            default: return tires;
        }
    }

    public float Value(UpgradeType t, int level)
    {
        var a = Table(t);
        return a[Mathf.Clamp(level, 1, MaxLevel) - 1];
    }

    /// -1 jika sudah level maksimum
    public int CostToNext(int level)
    {
        if (level >= MaxLevel) return -1;
        return costs[Mathf.Clamp(level - 1, 0, costs.Length - 1)];
    }

    public static string DisplayName(UpgradeType t)
    {
        switch (t)
        {
            case UpgradeType.Engine: return "ENGINE";
            case UpgradeType.Gearbox: return "GEARBOX";
            case UpgradeType.FuelTank: return "FUEL TANK";
            case UpgradeType.Boost: return "BOOST";
            case UpgradeType.Armor: return "ARMOR";
            default: return "TIRES";
        }
    }

    public static string Describe(UpgradeType t)
    {
        switch (t)
        {
            case UpgradeType.Engine: return "Tenaga di tanjakan";
            case UpgradeType.Gearbox: return "Kecepatan maksimum";
            case UpgradeType.FuelTank: return "Bahan bakar lebih banyak";
            case UpgradeType.Boost: return "Dorongan boost lebih kuat";
            case UpgradeType.Armor: return "Tabrak zombie, tidak melambat";
            default: return "Kontrol tilt di udara";
        }
    }
}
