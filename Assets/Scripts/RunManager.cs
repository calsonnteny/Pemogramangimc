using UnityEngine;

/// Mengelola satu run: jarak, uang, kondisi menang/kalah, banking uang ke garasi.
public class RunManager : MonoBehaviour
{
    public static RunManager Instance { get; private set; }

    public CarController car;
    public StageDef stage;
    public LevelInfo level;

    public int EarnedMoney { get; private set; }
    public int DistanceBonus { get; private set; }
    public int ZombiesHit;
    public float Distance { get; private set; }
    public bool RunOver { get; private set; }
    public bool Won { get; private set; }
    public string EndReason { get; private set; }
    public float EndTime { get; private set; }

    public string Message { get; private set; }
    float msgUntil;
    float maxDistance;

    public float Progress
    {
        get { return Mathf.Clamp01((car.transform.position.x - stage.startX) / (stage.length - stage.startX)); }
    }

    public bool MessageActive { get { return Time.time < msgUntil; } }

    public void Init(CarController c, StageDef s, LevelInfo info)
    {
        Instance = this;
        car = c;
        stage = s;
        level = info;
        car.Health.OnDied += () => Lose("MOBIL HANCUR");
        car.Fuel.OnFuelEmpty += () => Say("BAHAN BAKAR HABIS!", 3f);
        Say("STAGE " + s.number + " - GAS KE KANAN!", 3f);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Say(string msg, float seconds)
    {
        Message = msg;
        msgUntil = Time.time + seconds;
    }

    void Update()
    {
        if (RunOver || car == null) return;

        Distance = Mathf.Max(0f, car.transform.position.x - stage.startX);
        maxDistance = Mathf.Max(maxDistance, Distance);

        if (car.IsStalledForReal) { Lose("BAHAN BAKAR HABIS"); return; }
        if (car.IsFlippedTooLong) { Lose("MOBIL TERBALIK"); return; }
        if (car.transform.position.y < -14f) { Lose("JATUH KE JURANG"); return; }
    }

    public void AddMoney(int amount, Vector3 worldPos)
    {
        EarnedMoney += amount;
        Color c = amount >= 25 ? new Color(1f, 0.85f, 0.2f) : (amount >= 10 ? new Color(0.6f, 1f, 0.5f) : Color.white);
        FloatingText.Spawn(worldPos, "+$" + amount, c, amount >= 25 ? 1.4f : 1f);
    }

    public void Win()
    {
        if (RunOver) return;
        RunOver = true; Won = true; EndReason = "FINISH!";
        EndTime = Time.time;
        car.SetFinished();
        Bank();
        if (SaveManager.UnlockedStage <= stage.number && stage.number < StageDef.Count)
            SaveManager.UnlockedStage = stage.number + 1;
        Sfx.Play("win");
        Say("FINISH!", 5f);
    }

    public void Lose(string reason)
    {
        if (RunOver) return;
        RunOver = true; Won = false; EndReason = reason;
        EndTime = Time.time;
        car.SetCrashed();
        Bank();
        Sfx.Play("crash");
        Effects.Burst(car.transform.position + Vector3.up * 0.5f, new Color(1f, 0.55f, 0.15f), 18, Vector2.zero, 7f, 0.2f);
        Effects.Burst(car.transform.position + Vector3.up * 0.5f, new Color(0.2f, 0.2f, 0.2f), 10, Vector2.zero, 5f, 0.25f);
        if (CameraFollow.Instance != null) CameraFollow.Instance.Shake(0.35f, 0.5f);
        Say(reason, 5f);
    }

    /// Dibatalkan pemain (R / Esc): uang yang sudah didapat tetap masuk garasi.
    public void Abort()
    {
        if (RunOver) return;
        RunOver = true; Won = false; EndReason = "DIBATALKAN";
        EndTime = Time.time;
        Bank();
    }

    // Uang "Earned" (selama run) -> "Banked" (masuk garasi). Bonus jarak +1 per 10 unit.
    void Bank()
    {
        DistanceBonus = Mathf.FloorToInt(maxDistance / 10f);
        EarnedMoney += DistanceBonus;
        SaveManager.Money += EarnedMoney;
    }
}
