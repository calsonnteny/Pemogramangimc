using UnityEngine;

public enum GameState { Menu, Garage, Playing, Result }

/// Pengatur alur game: Menu -> Garasi (upgrade, pilih mobil & stage) -> Run -> Hasil -> Garasi.
/// Dibuat otomatis oleh Bootstrap, jadi cukup Play di scene kosong.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; }
    public int SelectedStage = 1;
    public int SelectedCar = 0;
    public Camera Cam;
    public CameraFollow Follow;

    GameUI ui;
    GameObject levelRoot;
    RunManager run;
    bool resultShown;

    void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Application.targetFrameRate = 60;

        SetupCamera();
        Sfx.Init(gameObject);

        SelectedCar = Mathf.Clamp(SaveManager.SelectedCar, 0, CarCatalog.All.Length - 1);
        SelectedStage = Mathf.Clamp(SaveManager.UnlockedStage, 1, StageDef.Count);

        ui = GameUI.Create(this);
        ShowMenu();
    }

    void SetupCamera()
    {
        Cam = Camera.main;
        if (Cam == null)
        {
            var g = new GameObject("Main Camera");
            g.tag = "MainCamera";
            Cam = g.AddComponent<Camera>();
        }
        if (Cam.GetComponent<AudioListener>() == null) Cam.gameObject.AddComponent<AudioListener>();
        Cam.orthographic = true;
        Cam.orthographicSize = 5.6f;
        Cam.clearFlags = CameraClearFlags.SolidColor;
        Cam.backgroundColor = new Color(0.1f, 0.07f, 0.1f);
        Cam.transform.position = new Vector3(0f, 0f, -10f);
        Follow = Cam.GetComponent<CameraFollow>();
        if (Follow == null) Follow = Cam.gameObject.AddComponent<CameraFollow>();
    }

    // ---------------- Layar ----------------
    void ShowMenu()
    {
        ClearLevel();
        State = GameState.Menu;
        ui.ShowMenu();
    }

    public void OpenGarage()
    {
        if (run != null && !run.RunOver) run.Abort();
        ClearLevel();
        State = GameState.Garage;
        ui.ShowGarage();
        Sfx.Play("click");
    }

    public void BeginRun()
    {
        StartRun();
    }

    public void Retry()
    {
        if (run != null && !run.RunOver) run.Abort();
        StartRun();
    }

    public void NextStage()
    {
        if (SelectedStage < StageDef.Count && SaveManager.UnlockedStage > SelectedStage)
        {
            SelectedStage++;
            StartRun();
        }
        else OpenGarage();
    }

    // ---------------- Garasi ----------------
    public void BuyUpgrade(UpgradeType t)
    {
        bool ok = SaveManager.TryBuy(t);
        Sfx.Play(ok ? "buy" : "deny");
        ui.RefreshGarage();
    }

    public void ChangeCar(int delta)
    {
        int n = CarCatalog.All.Length;
        SelectedCar = (SelectedCar + delta + n) % n;
        SaveManager.SelectedCar = SelectedCar;
        Sfx.Play("click");
        ui.RefreshGarage();
    }

    public void SelectStage(int n)
    {
        if (n < 1 || n > StageDef.Count || n > SaveManager.UnlockedStage) { Sfx.Play("deny"); return; }
        SelectedStage = n;
        Sfx.Play("click");
        ui.RefreshGarage();
    }

    public void ResetSave()
    {
        SaveManager.ResetAll();
        SelectedStage = 1;
        SelectedCar = 0;
        Sfx.Play("deny");
        ui.RefreshGarage();
    }

    // ---------------- Run ----------------
    void ClearLevel()
    {
        if (levelRoot != null) Destroy(levelRoot);
        levelRoot = null;
        run = null;
        if (Follow != null) Follow.target = null;
        if (Cam != null) Cam.transform.position = new Vector3(0f, 0f, -10f);
    }

    void StartRun()
    {
        ClearLevel();
        levelRoot = new GameObject("Level");
        var stage = StageDef.Get(SelectedStage);
        var info = LevelBuilder.Build(stage, levelRoot.transform, Cam.transform);

        var def = CarCatalog.All[SelectedCar];
        float gy = info.HeightAt(stage.startX);
        var car = CarController.Create(def, new Vector2(stage.startX, gy + def.wheelPx / def.ppu + 0.45f), levelRoot.transform);
        // Economy bensin per stage (menimpa nilai FuelTank upgrade untuk run ini).
        car.Fuel.Init(stage.startFuel, stage.fuelConsumptionRate);

        run = levelRoot.AddComponent<RunManager>();
        run.Init(car, stage, info);

        Follow.SetTarget(car.transform, -2f, info.RightLimit + 2f);
        ui.ShowHud(run);
        State = GameState.Playing;
        resultShown = false;
    }

    void ShowResult()
    {
        resultShown = true;
        State = GameState.Result;
        bool hasNext = run.Won && SelectedStage < StageDef.Count;
        ui.ShowResult(run, hasNext);
    }

    // ---------------- Input ----------------
    void Update()
    {
        switch (State)
        {
            case GameState.Menu:
                if (GameInput.Confirm) OpenGarage();
                break;

            case GameState.Garage:
                GarageInput();
                break;

            case GameState.Playing:
                PlayInput();
                break;

            case GameState.Result:
                ResultInput();
                break;
        }
    }

    void GarageInput()
    {
        if (GameInput.Pressed(K.Num1)) BuyUpgrade(UpgradeType.Engine);
        if (GameInput.Pressed(K.Num2)) BuyUpgrade(UpgradeType.Gearbox);
        if (GameInput.Pressed(K.Num3)) BuyUpgrade(UpgradeType.FuelTank);
        if (GameInput.Pressed(K.Num4)) BuyUpgrade(UpgradeType.Boost);
        if (GameInput.Pressed(K.Num5)) BuyUpgrade(UpgradeType.Armor);
        if (GameInput.Pressed(K.Num6)) BuyUpgrade(UpgradeType.Tires);
        if (GameInput.Pressed(K.Left) || GameInput.Pressed(K.A)) ChangeCar(-1);
        if (GameInput.Pressed(K.Right) || GameInput.Pressed(K.D)) ChangeCar(1);
        if (GameInput.Pressed(K.Up)) SelectStage(SelectedStage - 1);
        if (GameInput.Pressed(K.Down)) SelectStage(SelectedStage + 1);
        if (GameInput.Confirm) BeginRun();
    }

    void PlayInput()
    {
        if (run == null) return;
        if (GameInput.Pressed(K.R)) { Retry(); return; }
        if (GameInput.Pressed(K.Esc)) { OpenGarage(); return; }
        if (run.RunOver && !resultShown && Time.time - run.EndTime > (run.Won ? 1.5f : 1.6f))
            ShowResult();
    }

    void ResultInput()
    {
        bool hasNext = run != null && run.Won && SelectedStage < StageDef.Count;
        if (GameInput.Pressed(K.R)) { Retry(); return; }
        if (GameInput.Pressed(K.G)) { OpenGarage(); return; }
        if (GameInput.Pressed(K.N) && hasNext) { NextStage(); return; }
        if (GameInput.Confirm) { if (hasNext) NextStage(); else OpenGarage(); }
    }
}
