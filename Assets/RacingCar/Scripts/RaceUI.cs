using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RaceUI : MonoBehaviour
{
    static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
    static readonly Color Muted = new Color(0.72f, 0.76f, 0.82f);
    static readonly Color CardIdle = new Color(0.06f, 0.07f, 0.1f, 0.78f);
    static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.09f, 0.85f);

    RaceManager manager;
    Font font;
    GameObject menuRoot, hudRoot, resultsRoot;


    Image[] cardImages;
    RectTransform[] cardRects;
    Color[] accents;
    Text bestTimesText;

    Text timerText, carNameText, speedText, bannerText, toastText;
    RectTransform speedFill;
    Image speedFillImage;
    float toastUntil;

    Text resultTime, resultCar, resultRank;
    Text[] rankCol, timeCol, carCol;

    public void Build(RaceManager owner, GameObject[] carPrefabs)
    {
        manager = owner;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        EnsureEventSystem();

        GameObject canvasObject = new GameObject("RaceCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        BuildMenu(canvasObject.transform, carPrefabs);
        BuildHud(canvasObject.transform);
        BuildResults(canvasObject.transform);
        HideAll();
    }

    public void ShowMenu(int selected, List<Leaderboard.Entry> entries)
    {
        HideAll();
        menuRoot.SetActive(true);
        SetSelected(selected);

        StringBuilder sb = new StringBuilder("BEST TIMES\n");
        int count = Mathf.Min(5, entries.Count);
        if (count == 0) sb.Append("No runs yet");
        for (int i = 0; i < count; i++)
            sb.Append(i + 1).Append(".  ").Append(Leaderboard.FormatTime(entries[i].time))
              .Append("   ").Append(entries[i].car).Append('\n');
        bestTimesText.text = sb.ToString();
    }

    public void SetSelected(int selected)
    {
        for (int i = 0; i < cardImages.Length; i++)
        {
            bool on = i == selected;
            Color active = Color.Lerp(new Color(0.1f, 0.11f, 0.15f, 0.95f), accents[i], 0.45f);
            active.a = 0.95f;
            cardImages[i].color = on ? active : CardIdle;
            cardRects[i].localScale = Vector3.one * (on ? 1.05f : 1f);
        }
    }

    public void ShowHud(string carName)
    {
        HideAll();
        hudRoot.SetActive(true);
        carNameText.text = carName;
        timerText.text = Leaderboard.FormatTime(0f);
        SetSpeed(0f, 100f);
        SetBanner("");
        toastText.text = "";
    }

    public void SetTimer(float seconds) { timerText.text = Leaderboard.FormatTime(seconds); }

    public void SetBanner(string text) { bannerText.text = text; }

    public void Toast(string text, float seconds)
    {
        toastText.text = text;
        toastUntil = Time.time + seconds;
    }

    public void SetSpeed(float kmh, float topKmh)
    {
        speedText.text = Mathf.RoundToInt(kmh).ToString();
        float ratio = Mathf.Clamp01(kmh / Mathf.Max(1f, topKmh));
        speedFill.anchorMax = new Vector2(ratio, 1f);
        speedFillImage.color = Color.Lerp(new Color(0.2f, 0.9f, 0.4f), new Color(1f, 0.25f, 0.2f), ratio);
    }

    public void ShowResults(float time, string carName, int rank, List<Leaderboard.Entry> entries)
    {
        resultsRoot.SetActive(true);
        resultTime.text = Leaderboard.FormatTime(time);
        resultCar.text = "Car: " + carName;
        resultRank.text = rank == 0 ? "NEW RECORD!"
                        : rank > 0 ? "Rank #" + (rank + 1)
                        : "Outside the top " + Leaderboard.MaxEntries;

        for (int r = 0; r < rankCol.Length; r++)
        {
            bool has = r < entries.Count;
            Color color = r == rank ? Gold : (has ? Color.white : new Color(1f, 1f, 1f, 0.3f));
            rankCol[r].text = (r + 1) + ".";
            timeCol[r].text = has ? Leaderboard.FormatTime(entries[r].time) : "--:--.---";
            carCol[r].text = has ? entries[r].car : "";
            rankCol[r].color = timeCol[r].color = carCol[r].color = color;
        }
    }

    void HideAll()
    {
        menuRoot.SetActive(false);
        hudRoot.SetActive(false);
        resultsRoot.SetActive(false);
    }

    void Update()
    {
        if (toastText != null && toastText.text.Length > 0 && Time.time > toastUntil)
            toastText.text = "";
    }

    void BuildMenu(Transform root, GameObject[] prefabs)
    {
        RectTransform menu = NewRect("Menu", root);
        Stretch(menu);
        menuRoot = menu.gameObject;

        Text title = Label(menu, "RAYCAST RACER", 110, TextAnchor.UpperCenter, Color.white, FontStyle.Bold);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1400f, 140f));
        AddOutline(title);

        Text subtitle = Label(menu, "Choose your car", 44, TextAnchor.UpperCenter, Muted, FontStyle.Normal);
        Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1000f, 60f));
        AddOutline(subtitle);

        bestTimesText = Label(menu, "", 28, TextAnchor.UpperRight, Color.white, FontStyle.Normal);
        Place(bestTimesText.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(560f, 300f));
        AddOutline(bestTimesText);

        Button showcase = MakeButton(menu, "SHOWCASE (V)", new Vector2(320f, 64f),
                                     new Color(0.2f, 0.25f, 0.35f, 0.9f), manager.StartShowcase);
        Place(showcase.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(320f, 64f));

        Text hint = Label(menu, "A / D or arrow keys: choose   |   1 2 3: quick pick   |   Enter: race",
                          26, TextAnchor.MiddleCenter, Muted, FontStyle.Normal);
        Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1600f, 44f));
        AddOutline(hint);

        int count = prefabs.Length;
        cardImages = new Image[count];
        cardRects = new RectTransform[count];
        accents = new Color[count];

        const float cardW = 520f, cardH = 430f, gap = 40f;
        float totalWidth = count * cardW + (count - 1) * gap;

        for (int i = 0; i < count; i++)
        {
            int index = i;
            CarProfile profile = prefabs[i].GetComponent<CarProfile>();
            accents[i] = profile.accent;

            RectTransform card = NewRect("Card" + (i + 1), menu);
            float x = -totalWidth * 0.5f + cardW * 0.5f + i * (cardW + gap);
            Place(card, new Vector2(0.5f, 0f), new Vector2(x, 90f), new Vector2(cardW, cardH));
            cardRects[i] = card;

            Image background = card.gameObject.AddComponent<Image>();
            cardImages[i] = background;
            Button cardButton = card.gameObject.AddComponent<Button>();
            cardButton.targetGraphic = background;
            cardButton.transition = Selectable.Transition.None;
            cardButton.onClick.AddListener(() => manager.PreviewCar(index));

            RectTransform strip = NewRect("Accent", card);
            strip.gameObject.AddComponent<Image>().color = profile.accent;
            Place(strip, new Vector2(0f, 1f), Vector2.zero, new Vector2(cardW, 10f));

            Text carTitle = Label(card, (i + 1) + "   " + profile.displayName.ToUpper(), 40, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
            Place(carTitle.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(470f, 54f));

            Text description = Label(card, profile.description, 22, TextAnchor.UpperLeft, Muted, FontStyle.Normal, true);
            Place(description.rectTransform, new Vector2(0f, 1f), new Vector2(30f, -84f), new Vector2(460f, 84f));

            StatBar(card, "Top " + Mathf.RoundToInt(profile.TopSpeedKmh) + " km/h", profile.SpeedRating, profile.accent, -180f);
            StatBar(card, "Acceleration", profile.AccelerationRating, profile.accent, -218f);
            StatBar(card, "Grip", profile.GripRating, profile.accent, -256f);
            StatBar(card, "Suspension", profile.SuspensionRating, profile.accent, -294f);

            Button race = MakeButton(card, "RACE", new Vector2(460f, 72f), profile.accent, () => manager.StartRace(index));
            Place(race.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 25f), new Vector2(460f, 72f));
        }
    }

    void StatBar(Transform parent, string label, float value, Color color, float y)
    {
        RectTransform row = NewRect("Stat", parent);
        Place(row, new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(460f, 26f));

        Text text = Label(row, label, 22, TextAnchor.MiddleLeft, Muted, FontStyle.Normal);
        Place(text.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(200f, 26f));

        RectTransform bar = NewRect("Bar", row);
        bar.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
        Place(bar, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(250f, 16f));

        RectTransform fill = NewRect("Fill", bar);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        fill.gameObject.AddComponent<Image>().color = color;
    }


    void BuildHud(Transform root)
    {
        RectTransform hud = NewRect("Hud", root);
        Stretch(hud);
        hudRoot = hud.gameObject;

        RectTransform timerPanel = Panel(hud, "TimerPanel", PanelColor);
        Place(timerPanel, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(460f, 130f));
        timerText = Label(timerPanel, "00:00.000", 64, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Place(timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(440f, 80f));
        carNameText = Label(timerPanel, "", 28, TextAnchor.MiddleCenter, Muted, FontStyle.Normal);
        Place(carNameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(440f, 36f));

        RectTransform speedPanel = Panel(hud, "SpeedPanel", PanelColor);
        Place(speedPanel, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(460f, 250f));
        speedText = Label(speedPanel, "0", 130, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Place(speedText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(440f, 150f));
        Text unit = Label(speedPanel, "km/h", 40, TextAnchor.MiddleCenter, Muted, FontStyle.Normal);
        Place(unit.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(440f, 50f));

        RectTransform barBackground = NewRect("SpeedBar", speedPanel);
        barBackground.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
        Place(barBackground, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(400f, 26f));
        speedFill = NewRect("Fill", barBackground);
        speedFill.anchorMin = Vector2.zero;
        speedFill.anchorMax = new Vector2(0f, 1f);
        speedFill.offsetMin = speedFill.offsetMax = Vector2.zero;
        speedFillImage = speedFill.gameObject.AddComponent<Image>();

        bannerText = Label(hud, "", 170, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Place(bannerText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1400f, 240f));
        AddOutline(bannerText);

        toastText = Label(hud, "", 54, TextAnchor.MiddleCenter, new Color(1f, 0.4f, 0.35f), FontStyle.Bold);
        Place(toastText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(1400f, 80f));
        AddOutline(toastText);
    }


    void BuildResults(Transform root)
    {
        RectTransform results = NewRect("Results", root);
        Stretch(results);
        results.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.45f);
        resultsRoot = results.gameObject;

        RectTransform panel = Panel(results, "ResultsPanel", PanelColor);
        Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 960f));

        Text title = Label(panel, "FINISH!", 96, TextAnchor.MiddleCenter, Gold, FontStyle.Bold);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(900f, 120f));

        resultTime = Label(panel, "", 72, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Place(resultTime.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(900f, 100f));

        resultCar = Label(panel, "", 36, TextAnchor.MiddleCenter, Muted, FontStyle.Normal);
        Place(resultCar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(900f, 50f));

        resultRank = Label(panel, "", 34, TextAnchor.MiddleCenter, Gold, FontStyle.Bold);
        Place(resultRank.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -292f), new Vector2(900f, 48f));

        Text header = Label(panel, "HIGH SCORES", 34, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Place(header.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -345f), new Vector2(900f, 44f));

        int rows = Leaderboard.MaxEntries;
        rankCol = new Text[rows];
        timeCol = new Text[rows];
        carCol = new Text[rows];
        for (int r = 0; r < rows; r++)
        {
            float y = -395f - r * 36f;
            rankCol[r] = Label(panel, "", 28, TextAnchor.MiddleRight, Color.white, FontStyle.Normal);
            Place(rankCol[r].rectTransform, new Vector2(0f, 1f), new Vector2(100f, y), new Vector2(80f, 34f));
            timeCol[r] = Label(panel, "", 28, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal);
            Place(timeCol[r].rectTransform, new Vector2(0f, 1f), new Vector2(210f, y), new Vector2(300f, 34f));
            carCol[r] = Label(panel, "", 28, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal);
            Place(carCol[r].rectTransform, new Vector2(0f, 1f), new Vector2(540f, y), new Vector2(340f, 34f));
        }

        Button again = MakeButton(panel, "RACE AGAIN (Enter)", new Vector2(420f, 76f),
                                  new Color(0.15f, 0.55f, 0.3f, 1f), () => manager.StartRace(CurrentCarIndex()));
        Place(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(-230f, 30f), new Vector2(420f, 76f));

        Button menuButton = MakeButton(panel, "MAIN MENU (Esc)", new Vector2(420f, 76f),
                                       new Color(0.25f, 0.3f, 0.42f, 1f), manager.OpenMenu);
        Place(menuButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(230f, 30f), new Vector2(420f, 76f));
    }

    int CurrentCarIndex() { return manager.SelectedIndex; }


    void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.UI.InputSystemUIInputModule module =
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        module.AssignDefaultActions();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static RectTransform Panel(Transform parent, string name, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    Text Label(Transform parent, string text, int size, TextAnchor align, Color color, FontStyle style, bool wrap = false)
    {
        RectTransform rt = NewRect("Text", parent);
        Text t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.fontStyle = style;
        t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void AddOutline(Text t)
    {
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.85f);
        o.effectDistance = new Vector2(3f, -3f);
    }

    Button MakeButton(Transform parent, string label, Vector2 size, Color color, Action onClick)
    {
        RectTransform rt = NewRect("Button", parent);
        rt.sizeDelta = size;
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = color;

        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.88f, 0.88f, 0.88f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(0.88f, 0.88f, 0.88f);
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        button.colors = colors;
        button.onClick.AddListener(() => onClick());

        Text text = Label(rt, label, 34, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
        Stretch(text.rectTransform);
        return button;
    }
}
