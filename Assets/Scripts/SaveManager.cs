using UnityEngine;

/// Menyimpan uang, level upgrade, stage terbuka, dan mobil terpilih (PlayerPrefs).
public static class SaveManager
{
    public static int Money
    {
        get { return PlayerPrefs.GetInt("zrr_money", 0); }
        set { PlayerPrefs.SetInt("zrr_money", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static int UnlockedStage
    {
        get { return PlayerPrefs.GetInt("zrr_stage", 1); }
        set { PlayerPrefs.SetInt("zrr_stage", value); PlayerPrefs.Save(); }
    }

    public static int SelectedCar
    {
        get { return PlayerPrefs.GetInt("zrr_car", 0); }
        set { PlayerPrefs.SetInt("zrr_car", value); PlayerPrefs.Save(); }
    }

    public static int GetLevel(UpgradeType t)
    {
        return PlayerPrefs.GetInt("zrr_up_" + t.ToString(), 1);
    }

    public static void SetLevel(UpgradeType t, int level)
    {
        PlayerPrefs.SetInt("zrr_up_" + t.ToString(), level);
        PlayerPrefs.Save();
    }

    public static bool TryBuy(UpgradeType t)
    {
        var data = UpgradeData.Instance;
        int lvl = GetLevel(t);
        int cost = data.CostToNext(lvl);
        if (cost < 0 || Money < cost) return false;
        Money -= cost;
        SetLevel(t, lvl + 1);
        return true;
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey("zrr_money");
        PlayerPrefs.DeleteKey("zrr_stage");
        PlayerPrefs.DeleteKey("zrr_car");
        foreach (UpgradeType t in System.Enum.GetValues(typeof(UpgradeType)))
            PlayerPrefs.DeleteKey("zrr_up_" + t.ToString());
        PlayerPrefs.Save();
    }
}
