using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Helper pembuat UI lewat kode.
public static class UIKit
{
    static Font font;
    public static Font Font
    {
        get
        {
            if (font == null)
            {
#if UNITY_2022_2_OR_NEWER
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }
            return font;
        }
    }

    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static Image Box(Transform parent, string name, Color c, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var rt = NewRect(name, parent);
        Place(rt, anchor, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return img;
    }

    public static Text Label(Transform parent, string text, int size, Color c, TextAnchor align, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 boxSize)
    {
        var rt = NewRect("Label", parent);
        Place(rt, anchor, pivot, pos, boxSize);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = c;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        var sh = rt.gameObject.AddComponent<Shadow>();
        sh.effectDistance = new Vector2(2f, -2f);
        sh.effectColor = new Color(0f, 0f, 0f, 0.8f);
        return t;
    }

    public static Button MakeButton(Transform parent, string text, Color c, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, int fontSize, UnityAction onClick, out Text label)
    {
        var rt = NewRect("Button_" + text, parent);
        Place(rt, anchor, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.7f);
        b.colors = colors;
        if (onClick != null) b.onClick.AddListener(onClick);
        label = Label(rt, text, fontSize, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return b;
    }
}

public class SpriteAnimUI : MonoBehaviour
{
    public Image img;
    public Sprite[] frames;
    public float fps = 8f;
    float t;

    public void Set(Sprite[] f, float rate)
    {
        frames = f;
        fps = rate;
        t = 0f;
        if (img != null && f != null && f.Length > 0) img.sprite = f[0];
    }

    void Update()
    {
        if (img == null || frames == null || frames.Length == 0) return;
        t += Time.unscaledDeltaTime * fps;
        img.sprite = frames[((int)t) % frames.Length];
    }
}

public class UIBar
{
    public RectTransform fill;
    public void Set(float v)
    {
        v = Mathf.Clamp01(v);
        fill.anchorMax = new Vector2(v, 1f);
    }
}

/// Semua layar UI: Menu, Garasi (upgrade + pilih mobil + pilih stage), HUD, Hasil.
public class GameUI : MonoBehaviour
{
    GameManager gm;
    Canvas canvas;
    GameObject menuPanel, garagePanel, hudPanel, resultPanel;

    // HUD
    UIBar fuelBar, boostBar, healthBar, progressBar;
    Text speedText, moneyText, distText, msgText, hintText;
    RectTransform marker;
    RunManager run;

    // Garage
    Text garageMoney, carNameText, stageLabel;
    Image carPreview;
    SpriteAnimUI carPreviewAnim;
    class Row { public Text name, desc; public Image[] pips; public Button buy; public Text buyText; }
    readonly Row[] rows = new Row[6];
    Button[] stageButtons;
    Text[] stageButtonTexts;

    // Result
    Text resultTitle, resultInfo;
    Button nextButton;
    Text nextText;

    static readonly Color Gold = new Color(1f, 0.82f, 0.25f);
    static readonly Color Panel = new Color(0.10f, 0.09f, 0.12f, 1f);
    static readonly Color Orange = new Color(0.95f, 0.45f, 0.15f);
    static readonly Color Green = new Color(0.22f, 0.62f, 0.30f);
    static readonly Color Grey = new Color(0.32f, 0.32f, 0.38f);

    public static GameUI Create(GameManager gm)
    {
        var go = new GameObject("UI");
        go.transform.SetParent(gm.transform, false);
        var ui = go.AddComponent<GameUI>();
        ui.Build(gm);
        return ui;
    }

    void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.transform.SetParent(transform, false);
        es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var m = es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        m.AssignDefaultActions();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    void Build(GameManager g)
    {
        gm = g;
        EnsureEventSystem();

        var cgo = new GameObject("Canvas");
        cgo.transform.SetParent(transform, false);
        canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = cgo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        cgo.AddComponent<GraphicRaycaster>();

        BuildMenu();
        BuildGarage();
        BuildHud();
        BuildResult();
        HideAll();
    }

    GameObject NewPanel(string name, Color c)
    {
        var rt = UIKit.NewRect(name, canvas.transform);
        UIKit.Stretch(rt);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        return rt.gameObject;
    }

    static readonly Vector2 C = new Vector2(0.5f, 0.5f);

    // ===================== MENU =====================
    void BuildMenu()
    {
        menuPanel = NewPanel("Menu", new Color(0.10f, 0.07f, 0.10f, 1f));
        var p = menuPanel.transform;

        // dekorasi gradasi horizon
        UIKit.Box(p, "Glow", new Color(0.55f, 0.2f, 0.12f, 0.55f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920f, 420f));
        UIKit.Box(p, "Ground", new Color(0.18f, 0.12f, 0.10f, 1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920f, 150f));

        UIKit.Label(p, "ZOMBIE ROAD RUSH", 130, new Color(0.95f, 0.38f, 0.16f), TextAnchor.MiddleCenter, C, C, new Vector2(0f, 300f), new Vector2(1800f, 180f));
        UIKit.Label(p, "Kelompok 03  |  Pemrograman Gim C", 34, new Color(0.9f, 0.85f, 0.8f), TextAnchor.MiddleCenter, C, C, new Vector2(0f, 200f), new Vector2(1400f, 60f));

        // Zombie & mobil beranimasi
        var zImg = UIKit.Box(p, "ZombieAnim", Color.white, C, new Vector2(0.5f, 0f), new Vector2(-620f, -300f), new Vector2(260f, 540f));
        zImg.preserveAspect = true;
        var za = zImg.gameObject.AddComponent<SpriteAnimUI>();
        za.img = zImg;
        za.Set(SpriteLibrary.ZombieFrames(1, "Walk", 6, 100f), 7f);

        var cImg = UIKit.Box(p, "CarAnim", Color.white, C, C, new Vector2(520f, -130f), new Vector2(760f, 360f));
        cImg.preserveAspect = true;
        var ca = cImg.gameObject.AddComponent<SpriteAnimUI>();
        ca.img = cImg;
        ca.Set(SpriteLibrary.CarPreview(CarCatalog.All[0]), 8f);

        Text lbl;
        UIKit.MakeButton(p, "PLAY", Orange, C, C, new Vector2(0f, -60f), new Vector2(460f, 120f), 56, () => gm.OpenGarage(), out lbl);
        UIKit.Label(p, "tekan ENTER", 30, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter, C, C, new Vector2(0f, -150f), new Vector2(600f, 50f));
        UIKit.Label(p, "D / Panah Kanan = Gas    A / Panah Kiri = Rem & Mundur    SPASI = Boost    Kiri/Kanan di udara = Tilt", 30, Color.white, TextAnchor.MiddleCenter, C, C, new Vector2(0f, -420f), new Vector2(1800f, 50f));
    }

    // ===================== GARAGE =====================
    void BuildGarage()
    {
        garagePanel = NewPanel("Garage", Panel);
        var p = garagePanel.transform;

        UIKit.Box(p, "Floor", new Color(0.16f, 0.13f, 0.12f, 1f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920f, 120f));
        UIKit.Label(p, "GARAGE", 84, Orange, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -30f), new Vector2(700f, 110f));
        garageMoney = UIKit.Label(p, "$ 0", 64, Gold, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-60f, -40f), new Vector2(700f, 90f));

        // Pilih mobil
        carPreview = UIKit.Box(p, "CarPreview", Color.white, C, C, new Vector2(-560f, 130f), new Vector2(680f, 330f));
        carPreview.preserveAspect = true;
        carPreviewAnim = carPreview.gameObject.AddComponent<SpriteAnimUI>();
        carPreviewAnim.img = carPreview;
        carNameText = UIKit.Label(p, "JEEP", 54, Color.white, TextAnchor.MiddleCenter, C, C, new Vector2(-560f, -70f), new Vector2(600f, 80f));
        Text l;
        UIKit.MakeButton(p, "<", Grey, C, C, new Vector2(-900f, 130f), new Vector2(80f, 120f), 60, () => gm.ChangeCar(-1), out l);
        UIKit.MakeButton(p, ">", Grey, C, C, new Vector2(-220f, 130f), new Vector2(80f, 120f), 60, () => gm.ChangeCar(1), out l);

        // Baris upgrade
        float y0 = 360f;
        for (int i = 0; i < 6; i++)
        {
            var type = (UpgradeType)i;
            float y = y0 - i * 92f;
            var r = new Row();
            r.name = UIKit.Label(p, UpgradeData.DisplayName(type), 38, Color.white, TextAnchor.MiddleLeft, C, new Vector2(0f, 0.5f), new Vector2(20f, y + 14f), new Vector2(330f, 50f));
            r.desc = UIKit.Label(p, UpgradeData.Describe(type), 24, new Color(0.8f, 0.8f, 0.85f), TextAnchor.MiddleLeft, C, new Vector2(0f, 0.5f), new Vector2(20f, y - 22f), new Vector2(330f, 36f));
            r.pips = new Image[UpgradeData.MaxLevel];
            for (int k = 0; k < UpgradeData.MaxLevel; k++)
                r.pips[k] = UIKit.Box(p, "Pip", Grey, C, new Vector2(0f, 0.5f), new Vector2(360f + k * 42f, y), new Vector2(34f, 34f));
            int idx = i;
            r.buy = UIKit.MakeButton(p, "BUY", Green, C, new Vector2(0f, 0.5f), new Vector2(610f, y), new Vector2(330f, 74f), 30, () => gm.BuyUpgrade((UpgradeType)idx), out r.buyText);
            rows[i] = r;
        }

        // Pilih stage
        stageLabel = UIKit.Label(p, "STAGE", 34, Color.white, TextAnchor.MiddleLeft, C, new Vector2(0f, 0.5f), new Vector2(-920f, -250f), new Vector2(300f, 50f));
        stageButtons = new Button[StageDef.Count];
        stageButtonTexts = new Text[StageDef.Count];
        for (int i = 0; i < StageDef.Count; i++)
        {
            int n = i + 1;
            stageButtons[i] = UIKit.MakeButton(p, "STAGE " + n, Grey, C, C, new Vector2(-770f + i * 250f, -330f), new Vector2(230f, 90f), 34, () => gm.SelectStage(n), out stageButtonTexts[i]);
        }

        Text sl;
        UIKit.MakeButton(p, "START RUN", Orange, C, C, new Vector2(560f, -330f), new Vector2(560f, 120f), 52, () => gm.BeginRun(), out sl);
        UIKit.MakeButton(p, "RESET SAVE", new Color(0.5f, 0.2f, 0.2f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30f, 20f), new Vector2(240f, 56f), 24, () => gm.ResetSave(), out sl);
        UIKit.Label(p, "1-6 = beli upgrade   |   Kiri/Kanan = ganti mobil   |   Atas/Bawah = pilih stage   |   ENTER = mulai", 26, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter, C, C, new Vector2(0f, -480f), new Vector2(1800f, 40f));
    }

    public void RefreshGarage()
    {
        garageMoney.text = "$ " + SaveManager.Money;
        var def = CarCatalog.All[gm.SelectedCar];
        carNameText.text = def.name;
        carPreviewAnim.Set(SpriteLibrary.CarPreview(def), 8f);

        var data = UpgradeData.Instance;
        for (int i = 0; i < 6; i++)
        {
            var t = (UpgradeType)i;
            int lvl = SaveManager.GetLevel(t);
            var r = rows[i];
            for (int k = 0; k < r.pips.Length; k++)
                r.pips[k].color = k < lvl ? Orange : new Color(0.28f, 0.28f, 0.33f);
            int cost = data.CostToNext(lvl);
            if (cost < 0)
            {
                r.buyText.text = "MAX";
                r.buy.interactable = false;
            }
            else
            {
                r.buyText.text = "BELI $" + cost + "  [" + (i + 1) + "]";
                r.buy.interactable = SaveManager.Money >= cost;
            }
        }

        int unlocked = SaveManager.UnlockedStage;
        for (int i = 0; i < StageDef.Count; i++)
        {
            bool open = (i + 1) <= unlocked;
            stageButtons[i].interactable = open;
            stageButtonTexts[i].text = open ? "STAGE " + (i + 1) : "TERKUNCI";
            var img = stageButtons[i].GetComponent<Image>();
            img.color = (i + 1) == gm.SelectedStage ? Orange : Grey;
        }
    }

    // ===================== HUD =====================
    UIBar MakeBar(Transform p, string label, Color c, Vector2 pos, float width)
    {
        UIKit.Label(p, label, 24, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(pos.x, pos.y), new Vector2(100f, 30f));
        var bg = UIKit.Box(p, "BarBg", new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(pos.x + 110f, pos.y), new Vector2(width, 30f));
        var fillRt = UIKit.NewRect("Fill", bg.transform);
        UIKit.Stretch(fillRt);
        fillRt.offsetMin = new Vector2(3f, 3f);
        fillRt.offsetMax = new Vector2(-3f, -3f);
        var img = fillRt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
        var bar = new UIBar();
        bar.fill = fillRt;
        return bar;
    }

    void BuildHud()
    {
        hudPanel = UIKit.NewRect("HUD", canvas.transform).gameObject;
        UIKit.Stretch(hudPanel.GetComponent<RectTransform>());
        var p = hudPanel.transform;

        fuelBar = MakeBar(p, "FUEL", new Color(0.98f, 0.62f, 0.12f), new Vector2(40f, -40f), 420f);
        boostBar = MakeBar(p, "BOOST", new Color(0.25f, 0.8f, 1f), new Vector2(40f, -82f), 420f);
        healthBar = MakeBar(p, "HEALTH", new Color(0.9f, 0.25f, 0.25f), new Vector2(40f, -124f), 420f);

        moneyText = UIKit.Label(p, "$ 0", 56, Gold, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(500f, 70f));
        speedText = UIKit.Label(p, "0 u/s", 40, Color.white, TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -100f), new Vector2(500f, 50f));

        // progress stage
        var pbg = UIKit.Box(p, "ProgBg", new Color(0f, 0f, 0f, 0.55f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(720f, 16f));
        var pf = UIKit.NewRect("Fill", pbg.transform);
        UIKit.Stretch(pf);
        var pimg = pf.gameObject.AddComponent<Image>();
        pimg.color = new Color(0.4f, 0.9f, 0.4f);
        pimg.raycastTarget = false;
        progressBar = new UIBar { fill = pf };
        var mk = UIKit.Box(pbg.transform, "Marker", Color.white, new Vector2(0f, 0.5f), C, Vector2.zero, new Vector2(10f, 34f));
        marker = mk.rectTransform;
        distText = UIKit.Label(p, "0 / 100 m", 28, Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(500f, 40f));

        msgText = UIKit.Label(p, "", 80, Color.white, TextAnchor.MiddleCenter, C, C, new Vector2(0f, 220f), new Vector2(1800f, 120f));
        hintText = UIKit.Label(p, "D/→ GAS   A/← REM   SPASI BOOST   R ULANG   ESC GARASI".Replace("→", ">").Replace("←", "<"), 26, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1600f, 40f));
    }

    // ===================== RESULT =====================
    void BuildResult()
    {
        resultPanel = NewPanel("Result", new Color(0f, 0f, 0f, 0.65f));
        var p = resultPanel.transform;
        UIKit.Box(p, "Box", new Color(0.12f, 0.1f, 0.13f, 0.96f), C, C, Vector2.zero, new Vector2(1000f, 620f));
        resultTitle = UIKit.Label(p, "", 90, Orange, TextAnchor.MiddleCenter, C, C, new Vector2(0f, 190f), new Vector2(950f, 120f));
        resultInfo = UIKit.Label(p, "", 38, Color.white, TextAnchor.UpperCenter, C, C, new Vector2(0f, 60f), new Vector2(950f, 250f));
        Text l;
        nextButton = UIKit.MakeButton(p, "NEXT STAGE", Green, C, C, new Vector2(-330f, -210f), new Vector2(300f, 100f), 34, () => gm.NextStage(), out nextText);
        UIKit.MakeButton(p, "RETRY [R]", Orange, C, C, new Vector2(0f, -210f), new Vector2(300f, 100f), 34, () => gm.Retry(), out l);
        UIKit.MakeButton(p, "GARASI [G]", Grey, C, C, new Vector2(330f, -210f), new Vector2(300f, 100f), 34, () => gm.OpenGarage(), out l);
    }

    // ===================== Tampilkan layar =====================
    void HideAll()
    {
        menuPanel.SetActive(false);
        garagePanel.SetActive(false);
        hudPanel.SetActive(false);
        resultPanel.SetActive(false);
    }

    public void ShowMenu() { HideAll(); menuPanel.SetActive(true); }
    public void ShowGarage() { HideAll(); garagePanel.SetActive(true); RefreshGarage(); }
    public void ShowHud(RunManager r) { HideAll(); run = r; hudPanel.SetActive(true); }

    public void ShowResult(RunManager r, bool hasNext)
    {
        resultPanel.SetActive(true);
        resultTitle.text = r.Won ? "STAGE CLEAR!" : "GAGAL";
        resultTitle.color = r.Won ? new Color(0.45f, 0.95f, 0.45f) : new Color(0.95f, 0.35f, 0.3f);
        resultInfo.text = r.EndReason
            + "\n\nJarak: " + Mathf.RoundToInt(r.Distance) + " m   |   Zombie ditabrak: " + r.ZombiesHit
            + "\nUang didapat: $" + r.EarnedMoney + "  (bonus jarak $" + r.DistanceBonus + ")"
            + "\nTotal uang: $" + SaveManager.Money;
        nextButton.gameObject.SetActive(hasNext);
    }

    void Update()
    {
        if (!hudPanel.activeSelf || run == null || run.car == null) return;
        var car = run.car;
        fuelBar.Set(car.Fuel.Fuel / car.Fuel.maxFuel);
        boostBar.Set(car.Boost / car.maxBoost);
        healthBar.Set(car.Health.Health / car.Health.maxHealth);
        speedText.text = Mathf.RoundToInt(car.Speed) + " u/s";
        moneyText.text = "$ " + run.EarnedMoney;
        float prog = run.Progress;
        progressBar.Set(prog);
        var prt = (RectTransform)marker.parent;
        marker.anchoredPosition = new Vector2(prog * prt.rect.width, 0f);
        distText.text = Mathf.RoundToInt(run.Distance) + " / " + Mathf.RoundToInt(run.stage.length - run.stage.startX) + " m";

        bool show = run.MessageActive;
        msgText.text = show ? run.Message : "";

        // Fuel rendah berkedip
        float f = car.Fuel.Fuel / car.Fuel.maxFuel;
        var fillImg = fuelBar.fill.GetComponent<Image>();
        fillImg.color = (f < 0.25f && Mathf.Sin(Time.time * 10f) > 0f) ? new Color(1f, 0.2f, 0.2f) : new Color(0.98f, 0.62f, 0.12f);
    }
}
