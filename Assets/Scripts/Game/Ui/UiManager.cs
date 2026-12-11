using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Text;


#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

public class UiManager : MonoBehaviour
{
    Dictionary<string, Color> palette = new Dictionary<string, Color>()
{
    { "P_DarkGreen", new Color(0.1216f, 0.1412f, 0.0392f, 1f) },
    { "P_Green", new Color(0.2235f, 0.3412f, 0.1098f, 1f) },
    { "P_LightGreen", new Color(0.6471f, 0.5490f, 0.1529f, 1f) },
    { "P_Yellow", new Color(0.9373f, 0.6745f, 0.1569f, 1f) },
    { "P_Tan", new Color(0.9373f, 0.8471f, 0.6314f, 1f) },

    { "P_DarkBlue", new Color(0.0941f, 0.2471f, 0.2235f, 1f) },
    { "P_DeepBlue", new Color(0.1529f, 0.3922f, 0.4078f, 1f) },
    { "P_Cyan", new Color(0.2353f, 0.6235f, 0.6118f, 1f) },

    { "P_VeryDarkBrown", new Color(0.1647f, 0.1137f, 0.0510f, 1f) },
    { "P_DarkBrown", new Color(0.2235f, 0.1647f, 0.1098f, 1f) },
    { "P_GrayBrown", new Color(0.4078f, 0.2980f, 0.2353f, 1f) },
    { "P_DimBrown", new Color(0.2706f, 0.1373f, 0.0510f, 1f) },
    { "P_LightDimBrown", new Color(0.2118f, 0.0902f, 0.0471f, 1f) },

    { "P_DarkRed", new Color(0.3333f, 0.0588f, 0.0392f, 1f) },
    { "P_Red", new Color(0.6078f, 0.1020f, 0.0392f, 1f) },

    { "P_LightBone", new Vector4(0.9490f, 0.9216f, 0.8667f, 1f) },
    { "P_SoftGray", new Color(0.4078f, 0.3843f, 0.3608f, 1f) }
};

    //////////////////////////////////////////////////////////////////////////////////////
    static readonly Color P_Dim = new Color(0f, 0f, 0f, 0.55f); // Semi-transparent black
    static readonly Color ButtonBg = new Color(1f, 1f, 1f, 0.8f);

    const string LastNameKey = "hordes_last_player_name";
    const float TopBarHeight = 130f;
    const float SidePanelWidth = 440f;
    const float BottomBarHeight = 150f;

    //////////////////////////////////////////////////////////////////////////////////////

    private GameManager gm;
    private VillageView village;
    private GameObject menuPanel, hudPanel, loadingPanel, questPanel, reportPanel, deadPanel, toastPanel;
    private RectTransform canvasRt;
    private RectTransform safeRt;   // Toute l'UI vit dans la Safe Area
    private RectTransform viewArea; // Zone libre où la caméra cadre le village
    private Rect lastSafe; // Screen Safe Area
    private Sprite round;
    private Font font;

    // Menu
    Text hudTitle, hudSubTitle, hudTextSupp;
    InputField nameInput;

    // HUD de jeu
    Text dayText, timerText, actionsText, statusText, infoText;
    readonly List<Image> actionPips = new List<Image>();
    readonly Text[] resourceTexts = new Text[ResourceInfo.Count];
    readonly List<BuildItem> buildItems = new List<BuildItem>();
    Button questButton;

    // Expéditions
    readonly List<QuestRow> questRows = new List<QuestRow>();
    Text activeQuestsText;

    // Rapports / toast
    Text reportTitle, reportBody;
    readonly Queue<string[]> pendingReports = new Queue<string[]>();
    Text toastText;
    CanvasGroup toastGroup;
    float toastUntil;

    // Infos survol
    string panelInfo, worldInfo;
    long lastTimerSecond = -1;

    class BuildItem
    {
        public BuildingDef def;
        public Image bg;
        public Text name, cost;
    }

    class QuestRow
    {
        public QuestDef def;
        public Button button;
    }

    public bool IsModalOpen
    {
        get { return questPanel.activeSelf || reportPanel.activeSelf || deadPanel.activeSelf; }
    }

    //////////////////////////////////////////////////////////////////////////////////////
    //////////////////////////////////////////////////////////////////////////////////////

    void Update()
    {
        if (safeRt != null && Screen.safeArea != lastSafe)
        {
            lastSafe = Screen.safeArea;
            ApplySafeArea(safeRt);
        }

        loadingPanel.SetActive(gm.Busy && !gm.Connected);

        UpdateToast();

        if (!gm.Connected || gm.State == null) return;

        UpdateTimer();
        if (questPanel.activeSelf) UpdateActiveQuests();
        RefreshInfo();
    }

    public void Build(GameManager _gm)
    {
        gm = _gm;
        font = GetFont();
        round = MakeRoundedSprite();

        CreateEventSystem();
        CreateCanvas();

        safeRt = Panel("SafeArea", canvasRt, new Color(0, 0, 0, 0));
        ApplySafeArea(safeRt);
        lastSafe = Screen.safeArea;

        BuildMenu();
        BuildGameHud();
        BuildQuestPanel();
        BuildReportPanel();
        BuildDeadPanel();
        BuildLoading();
        BuildToast();

        ShowMenu();

        gm.OnConnected += ShowGame;
        gm.OnStateChanged += RefreshHud;
        gm.OnReports += HandleReports;
        gm.OnError += ShowToast;
    }

    public void SetVillage(VillageView view)
    {
        village = view;
    }

    private void CreateEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem");
        go.transform.SetParent(transform, false);
        go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        go.AddComponent<InputSystemUIInputModule>();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    private void CreateCanvas()
    {
        var go = new GameObject("Canvas");
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

#if UNITY_ANDROID || UNITY_IOS
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
#else
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
#endif

        go.AddComponent<GraphicRaycaster>();
        canvasRt = go.GetComponent<RectTransform>();
    }

    //////////////////////////////////////////////////////////////////////////////////////
    // MENU PRINCIPAL
    //////////////////////////////////////////////////////////////////////////////////////

    private void BuildMenu()
    {
        // Version PC. La version mobile (portrait) sera à faire plus tard.
        var p = Panel("Menu", safeRt, palette["P_SoftGray"]);
        menuPanel = p.gameObject;

        hudTitle = MakeText(p, "HORDES", 150, palette["P_LightBone"], A(0.5f, 0.84f), Vector2.zero, new Vector2(800f, 190f));
        AddShadow(hudTitle);

        hudSubTitle = MakeText(p, "Saurez-vous survivre ?", 42, palette["P_LightBone"], A(0.5f, 0.75f), Vector2.zero, new Vector2(700f, 70f));
        AddShadow(hudSubTitle);

        string mode = GameConfig.UseMockServer ? "Serveur local (hors ligne)" : "Serveur : " + GameConfig.ServerUrl;
        hudTextSupp = MakeText(p, mode, 30, palette["P_LightBone"], A(0.5f, 0.08f), Vector2.zero, new Vector2(900f, 60f));
        AddShadow(hudTextSupp);

        MakeButton(p, "☼", A(1f, 1f), new Vector2(-55f, -55f), ButtonBg, palette["P_DarkGreen"], () => gm.Settings(), 34, new Vector2(20f, 20f));

        nameInput = MakeInput(p, "Votre pseudo…", A(0.5f, 0.635f), new Vector2(520f, 76f));
        nameInput.text = PlayerPrefs.GetString(LastNameKey, "");

        MakeButton(p, "Join your village", A(0.5f, 0.52f), Vector2.zero, ButtonBg, palette["P_DarkGreen"], OnJoinClicked, 40);

        MakeButton(p, "Visit villages", A(0.5f, 0.41f), Vector2.zero, ButtonBg, palette["P_DarkGreen"], () => ShowToast("Bientôt : visiter les villages des autres joueurs."), 40);

        MakeButton(p, "Quit", A(0.5f, 0.30f), Vector2.zero, ButtonBg, palette["P_DarkGreen"], QuitGame, 40);
    }

    private void OnJoinClicked()
    {
        string playerName = nameInput.text.Trim();
        if (playerName.Length == 0) { ShowToast("Entrez un pseudo pour rejoindre votre village."); return; }
        PlayerPrefs.SetString(LastNameKey, playerName);
        gm.Connect(playerName);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ShowMenu()
    {
        menuPanel.SetActive(true);
        hudPanel.SetActive(false);
        questPanel.SetActive(false);
        reportPanel.SetActive(false);
        deadPanel.SetActive(false);
    }

    private void ShowGame()
    {
        menuPanel.SetActive(false);
        hudPanel.SetActive(true);
        RefreshHud();
    }

    //////////////////////////////////////////////////////////////////////////////////////
    // HUD DE JEU
    //////////////////////////////////////////////////////////////////////////////////////

    private void BuildGameHud()
    {
        var p = Panel("Game", safeRt, new Color(0, 0, 0, 0)); // transparent : les clics passent au village
        hudPanel = p.gameObject;

        // Zone où la caméra cadre la grille
        viewArea = NewRectTransform("ViewArea", p);
        Stretch(viewArea);
        viewArea.offsetMin = new Vector2(20f, BottomBarHeight);
        viewArea.offsetMax = new Vector2(-SidePanelWidth - 30f, -TopBarHeight - 10f);

        BuildTopBar(p);
        BuildSidePanel(p);
        BuildBottomBar(p);
    }

    private void BuildTopBar(RectTransform parent)
    {
        var bar = NewRectTransform("TopBar", parent);
        bar.anchorMin = new Vector2(0f, 1f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.sizeDelta = new Vector2(0f, TopBarHeight);
        bar.anchoredPosition = Vector2.zero;
        var bg = bar.gameObject.AddComponent<Image>();
        bg.color = WithAlpha(palette["P_VeryDarkBrown"], 0.92f);

        // Ligne 1 : jour · timer · actions
        dayText = Label(bar, "JOUR 1", 38, palette["P_Yellow"], A(0f, 1f), new Vector2(30f, -14f), new Vector2(300f, 50f), TextAnchor.MiddleLeft);
        timerText = Label(bar, "", 34, palette["P_LightBone"], A(0.5f, 1f), new Vector2(0f, -14f), new Vector2(800f, 50f), TextAnchor.MiddleCenter);
        AddShadow(timerText);

        var pips = NewRectTransform("ActionPips", bar);
        Place(pips, A(1f, 1f), new Vector2(-30f, -26f), new Vector2(10 * 32f, 26f));
        var layout = pips.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 6f;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        for (int i = 0; i < GameRules.ActionsPerDay; i++)
        {
            var pip = NewRectTransform("Pip", pips).gameObject.AddComponent<Image>();
            pip.sprite = round;
            pip.type = Image.Type.Sliced;
            pip.pixelsPerUnitMultiplier = 4f;
            actionPips.Add(pip);
        }
        actionsText = Label(bar, "Actions 10/10", 28, palette["P_LightBone"], A(1f, 1f), new Vector2(-370f, -14f), new Vector2(260f, 50f), TextAnchor.MiddleRight);

        // Ligne 2 : ressources · citoyens / défense / horde
        for (int i = 0; i < ResourceInfo.Count; i++)
        {
            float x = 30f + i * 200f;
            var icon = MakeImage(bar, BuildingArt.ResourceColor(i), A(0f, 1f), new Vector2(x, -82f), new Vector2(24f, 24f), round);
            icon.pixelsPerUnitMultiplier = 4f;
            resourceTexts[i] = Label(bar, "", 28, palette["P_Tan"], A(0f, 1f), new Vector2(x + 34f, -74f), new Vector2(160f, 40f), TextAnchor.MiddleLeft);
        }

        statusText = Label(bar, "", 28, palette["P_Tan"], A(1f, 1f), new Vector2(-30f, -74f), new Vector2(900f, 40f), TextAnchor.MiddleRight);
    }

    private void BuildSidePanel(RectTransform parent)
    {
        var panel = NewRectTransform("BuildPanel", parent);
        panel.anchorMin = new Vector2(1f, 0f);
        panel.anchorMax = new Vector2(1f, 1f);
        panel.pivot = new Vector2(1f, 0.5f);
        panel.offsetMin = new Vector2(-SidePanelWidth - 10f, 10f);
        panel.offsetMax = new Vector2(-10f, -TopBarHeight - 10f);
        var bg = panel.gameObject.AddComponent<Image>();
        bg.sprite = round;
        bg.type = Image.Type.Sliced;
        bg.color = WithAlpha(palette["P_DarkBrown"], 0.94f);

        Label(panel, "CONSTRUCTIONS", 30, palette["P_Yellow"], A(0.5f, 1f), new Vector2(0f, -14f), new Vector2(400f, 44f), TextAnchor.MiddleCenter);

        int i = 0;
        foreach (var def in GameDatabase.Buildings)
        {
            if (!def.buildable) continue;
            buildItems.Add(MakeBuildItem(panel, def, -64f - i * 76f));
            i++;
        }
    }

    private BuildItem MakeBuildItem(RectTransform parent, BuildingDef def, float y)
    {
        var rt = NewRectTransform(def.name, parent);
        Place(rt, A(0.5f, 1f), new Vector2(0f, y), new Vector2(SidePanelWidth - 30f, 70f));

        var item = new BuildItem { def = def };
        item.bg = rt.gameObject.AddComponent<Image>();
        item.bg.sprite = round;
        item.bg.type = Image.Type.Sliced;
        item.bg.pixelsPerUnitMultiplier = 2f;

        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = item.bg;
        b.onClick.AddListener(() => TogglePlacement(def));
        AddHover(rt.gameObject, () => DescribeBuilding(def));

        var icon = MakeImage(rt, Color.white, A(0f, 0.5f), new Vector2(10f, 0f), new Vector2(52f, 52f), BuildingArt.Get(def.id));
        icon.preserveAspect = true;

        item.name = Label(rt, def.name, 25, palette["P_LightBone"], A(0f, 1f), new Vector2(74f, -6f), new Vector2(330f, 32f), TextAnchor.MiddleLeft);
        item.cost = Label(rt, "", 19, palette["P_Tan"], A(0f, 0f), new Vector2(74f, 6f), new Vector2(330f, 28f), TextAnchor.MiddleLeft, FontStyle.Normal);
        return item;
    }

    private void BuildBottomBar(RectTransform parent)
    {
        questButton = MakeButton(parent, "EXPÉDITIONS", A(0f, 0f), new Vector2(170f, 60f), ButtonBg, palette["P_DarkGreen"], OpenQuests, 36);

        if (GameConfig.ShowDebugTools)
            MakeButton(parent, "Debug : passer à la nuit", A(0f, 0f), new Vector2(530f, 60f), new Color(1f, 0.85f, 0.8f, 0.7f), palette["P_DarkRed"], () => gm.DebugSkipToNight(), 22, new Vector2(24f, 14f));

        infoText = Label(parent, "", 24, palette["P_LightBone"], A(0f, 0f), new Vector2(30f, 108f), new Vector2(1400f, 36f), TextAnchor.MiddleLeft, FontStyle.Normal);
        AddShadow(infoText);
    }

    private void RefreshHud()
    {
        var s = gm.State;
        if (s == null || dayText == null) return;

        dayText.text = "JOUR " + s.day;
        actionsText.text = "Actions " + s.actions + "/" + GameRules.ActionsPerDay;
        for (int i = 0; i < actionPips.Count; i++)
            actionPips[i].color = i < s.actions ? palette["P_Yellow"] : WithAlpha(palette["P_GrayBrown"], 0.7f);

        for (int i = 0; i < ResourceInfo.Count; i++)
            resourceTexts[i].text = ResourceInfo.ShortNames[i] + "  " + s.resources[i];

        // Défense / horde / citoyens
        string horde = "???";
        if (GameSimulation.CanEstimateHorde(s))
        {
            int min, max;
            GameSimulation.HordeEstimate(s, out min, out max);
            horde = min + "-" + max;
        }
        int water = GameRules.WaterNeeded(s.citizens);
        statusText.text = "Citoyens " + s.citizens + "   ·   Défense " + GameSimulation.ComputeDefense(s) +
                          "   ·   Horde " + horde + "   ·   Soif " + water + " Eau/nuit";

        foreach (var item in buildItems)
        {
            var def = item.def;
            bool limitReached = def.limit > 0 && GameSimulation.CountBuilding(s, def.id) >= def.limit;
            bool affordable = s.actions >= def.actionCost && GameSimulation.HasResources(s, def.cost) && !limitReached;
            bool selected = village != null && village.Placing == def;

            item.bg.color = selected ? palette["P_Green"] : WithAlpha(palette["P_GrayBrown"], affordable ? 0.75f : 0.35f);
            item.name.color = affordable ? palette["P_LightBone"] : palette["P_SoftGray"];
            item.cost.color = affordable ? palette["P_Tan"] : new Color(0.85f, 0.45f, 0.35f);
            item.cost.text = limitReached
                ? "Maximum atteint (" + def.limit + ")"
                : def.actionCost + " action" + (def.actionCost > 1 ? "s" : "") + "  ·  " + ResourceInfo.Format(def.cost, "", true);
        }

        foreach (var row in questRows)
            row.button.interactable = !s.dead && s.actions >= row.def.actionCost && s.quests.Count < GameRules.MaxActiveQuests;

        questButton.GetComponentInChildren<Text>().text = s.quests.Count > 0 ? "EXPÉDITIONS (" + s.quests.Count + ")" : "EXPÉDITIONS";

        UpdateDeadPanel();
        lastTimerSecond = -1;
    }

    private void UpdateTimer()
    {
        var s = gm.State;
        long ms = gm.MsUntilAttack;
        long sec = ms / 1000;
        if (sec == lastTimerSecond) return;
        lastTimerSecond = sec;

        if (s.dead) { timerText.text = "La ville est tombée"; timerText.color = palette["P_Red"]; return; }

        timerText.text = ms <= 0 ? "La horde attaque…" : "La horde attaque dans " + FormatDuration(ms);
        timerText.color = gm.DayProgress > 0.9f ? new Color(1f, 0.45f, 0.3f) : palette["P_LightBone"];
    }

    //////////////////////////////////////////////////////////////////////////////////////
    // CONSTRUCTION
    //////////////////////////////////////////////////////////////////////////////////////

    private void TogglePlacement(BuildingDef def)
    {
        if (village == null) return;
        village.SetPlacement(village.Placing == def ? null : def);
        RefreshHud();
    }

    public void CancelPlacement()
    {
        if (village == null || village.Placing == null) return;
        village.SetPlacement(null);
        RefreshHud();
    }

    public static string DescribeBuilding(BuildingDef def)
    {
        string effect = def.EffectText();
        return def.name + (effect.Length > 0 ? "  —  " + effect : "") + "  —  " + def.description;
    }

    public void SetWorldInfo(string info)
    {
        worldInfo = info;
    }

    private void RefreshInfo()
    {
        string text = panelInfo ?? worldInfo;
        if (text == null && village != null && village.Placing != null)
            text = "Placer : " + village.Placing.name + "   ·   Clic gauche : construire   ·   Clic droit / Échap : annuler";
        if (text == null)
            text = "Choisissez une construction à droite, ou lancez une expédition pour trouver des ressources.";
        if (infoText.text != text) infoText.text = text;
    }

    /// <summary>Rectangle (pixels écran) de la zone libre, utilisé par la caméra.</summary>
    public Rect GetViewAreaScreenRect()
    {
        if (viewArea == null) return new Rect(0, 0, Screen.width, Screen.height);
        var corners = new Vector3[4];
        viewArea.GetWorldCorners(corners); // Canvas Overlay : coordonnées monde = pixels écran
        return new Rect(corners[0].x, corners[0].y, corners[2].x - corners[0].x, corners[2].y - corners[0].y);
    }

    //////////////////////////////////////////////////////////////////////////////////////
    // EXPÉDITIONS
    //////////////////////////////////////////////////////////////////////////////////////

    private void BuildQuestPanel()
    {
        var overlay = Panel("Quests", safeRt, P_Dim);
        questPanel = overlay.gameObject;

        var box = NewRectTransform("Box", overlay);
        Place(box, A(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 900f));
        var bg = box.gameObject.AddComponent<Image>();
        bg.sprite = round;
        bg.type = Image.Type.Sliced;
        bg.color = palette["P_DarkBrown"];

        Label(box, "EXPÉDITIONS", 46, palette["P_Yellow"], A(0.5f, 1f), new Vector2(0f, -20f), new Vector2(900f, 60f), TextAnchor.MiddleCenter);
        Label(box, "Envoyez un citoyen fouiller l'Outre-Monde. Chaque expédition coûte des actions : " +
                   "autant d'actions en moins pour construire avant la nuit. " + GameRules.MaxActiveQuests + " expéditions maximum en même temps.",
              22, palette["P_Tan"], A(0.5f, 1f), new Vector2(0f, -84f), new Vector2(960f, 60f), TextAnchor.UpperCenter, FontStyle.Normal, true);

        int i = 0;
        foreach (var q in GameDatabase.Quests)
        {
            questRows.Add(MakeQuestRow(box, q, -160f - i * 106f));
            i++;
        }

        Label(box, "EN COURS", 28, palette["P_Yellow"], A(0f, 0f), new Vector2(40f, 160f), new Vector2(400f, 40f), TextAnchor.MiddleLeft);
        activeQuestsText = Label(box, "", 22, palette["P_LightBone"], A(0f, 0f), new Vector2(40f, 90f), new Vector2(960f, 70f), TextAnchor.UpperLeft, FontStyle.Normal, true);

        MakeButton(box, "Fermer", A(0.5f, 0f), new Vector2(0f, 50f), ButtonBg, palette["P_DarkGreen"], () => questPanel.SetActive(false), 30);
    }

    private QuestRow MakeQuestRow(RectTransform parent, QuestDef q, float y)
    {
        var rt = NewRectTransform(q.name, parent);
        Place(rt, A(0.5f, 1f), new Vector2(0f, y), new Vector2(960f, 96f));
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = round;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 2f;
        bg.color = WithAlpha(palette["P_GrayBrown"], 0.6f);

        Label(rt, q.name, 28, palette["P_LightBone"], A(0f, 1f), new Vector2(20f, -6f), new Vector2(700f, 34f), TextAnchor.MiddleLeft);
        Label(rt, q.description, 19, palette["P_Tan"], A(0f, 1f), new Vector2(20f, -38f), new Vector2(720f, 26f), TextAnchor.MiddleLeft, FontStyle.Italic);

        string loot = LootRange(q);
        string risk = q.lossChance > 0f ? "   ·   risque " + Mathf.RoundToInt(q.lossChance * 100f) + " %" : "";
        Label(rt, q.actionCost + " action" + (q.actionCost > 1 ? "s" : "") + "   ·   " + FormatDuration(q.durationSeconds * 1000L) + "   ·   " + loot + risk,
              19, palette["P_Yellow"], A(0f, 0f), new Vector2(20f, 6f), new Vector2(720f, 26f), TextAnchor.MiddleLeft, FontStyle.Normal);

        var button = MakeButton(rt, "Partir", A(1f, 0.5f), new Vector2(-90f, 0f), ButtonBg, palette["P_DarkGreen"], () => gm.StartQuest(q.id), 28);
        return new QuestRow { def = q, button = button };
    }

    private void OpenQuests()
    {
        CancelPlacement();
        questPanel.SetActive(true);
        RefreshHud();
        UpdateActiveQuests();
    }

    private void UpdateActiveQuests()
    {
        var s = gm.State;
        if (s == null) return;
        if (s.quests.Count == 0) { activeQuestsText.text = "Aucune expédition en cours."; return; }

        var sb = new StringBuilder();
        long now = gm.ServerNowMs;
        foreach (var q in s.quests)
        {
            var def = GameDatabase.GetQuest(q.questId);
            long left = q.endMs - now;
            sb.Append(def != null ? def.name : q.questId)
              .Append("  —  ")
              .Append(left > 0 ? "retour dans " + FormatDuration(left) : "retour imminent…")
              .Append('\n');
        }
        activeQuestsText.text = sb.ToString().TrimEnd();
    }

    private static string LootRange(QuestDef q)
    {
        var parts = new List<string>();
        for (int i = 0; i < ResourceInfo.Count; i++)
        {
            if (q.lootMax[i] <= 0) continue;
            parts.Add(q.lootMin[i] + "-" + q.lootMax[i] + " " + ResourceInfo.ShortNames[i]);
        }
        return string.Join(", ", parts);
    }

    //////////////////////////////////////////////////////////////////////////////////////
    // RAPPORTS (nuit / retour d'expédition)
    //////////////////////////////////////////////////////////////////////////////////////

    private void BuildReportPanel()
    {
        var overlay = Panel("Report", safeRt, P_Dim);
        reportPanel = overlay.gameObject;

        var box = NewRectTransform("Box", overlay);
        Place(box, A(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 680f));
        var bg = box.gameObject.AddComponent<Image>();
        bg.sprite = round;
        bg.type = Image.Type.Sliced;
        bg.color = palette["P_VeryDarkBrown"];

        reportTitle = Label(box, "", 46, palette["P_Yellow"], A(0.5f, 1f), new Vector2(0f, -24f), new Vector2(820f, 60f), TextAnchor.MiddleCenter);
        AddShadow(reportTitle);
        reportBody = Label(box, "", 27, palette["P_LightBone"], A(0.5f, 1f), new Vector2(0f, -104f), new Vector2(780f, 450f), TextAnchor.UpperLeft, FontStyle.Normal, true);
        reportBody.supportRichText = true;
        reportBody.lineSpacing = 1.15f;

        MakeButton(box, "Continuer", A(0.5f, 0f), new Vector2(0f, 56f), ButtonBg, palette["P_DarkGreen"], NextReport, 32);
    }

    private void HandleReports(List<AttackReport> attacks, List<QuestReport> quests)
    {
        // Retours d'expédition : un simple toast s'il n'y a pas eu d'attaque
        if (quests.Count > 0)
        {
            var sb = new StringBuilder();
            foreach (var q in quests)
            {
                if (sb.Length > 0) sb.Append("\n");
                sb.Append("Retour : ").Append(q.questName).Append("  →  ").Append(ResourceInfo.Format(q.loot, "+"));
                if (q.citizenLost) sb.Append("  (un citoyen n'est pas revenu…)");
            }
            ShowToast(sb.ToString(), 5f);
        }

        foreach (var r in attacks) pendingReports.Enqueue(new[] { "NUIT DU JOUR " + r.day, FormatAttack(r) });

        if (!reportPanel.activeSelf && pendingReports.Count > 0)
        {
            CancelPlacement();
            questPanel.SetActive(false);
            NextReport();
        }
    }

    private string FormatAttack(AttackReport r)
    {
        var sb = new StringBuilder();
        sb.Append("La horde : <b>").Append(r.horde).Append(" zombies</b>\n");
        sb.Append("Vos défenses : <b>").Append(r.defense).Append("</b>\n\n");

        if (r.overflow <= 0)
            sb.Append("<color=#A5C36A>Les défenses ont tenu. Personne n'est entré.</color>\n");
        else
        {
            sb.Append("<color=#E0603C>").Append(r.overflow).Append(" zombies ont franchi les défenses.</color>\n");
            if (r.deaths > 0) sb.Append("Citoyens dévorés : ").Append(r.deaths).Append("\n");
            if (r.destroyed.Count > 0) sb.Append("Bâtiments détruits : ").Append(string.Join(", ", r.destroyed.ToArray())).Append("\n");
        }

        if (!ResourceInfo.IsEmpty(r.produced)) sb.Append("Production de la nuit : ").Append(ResourceInfo.Format(r.produced, "+")).Append("\n");
        sb.Append("Eau consommée : ").Append(r.waterUsed).Append("\n");
        if (r.thirstDeaths > 0) sb.Append("<color=#E0603C>Morts de soif : ").Append(r.thirstDeaths).Append("</color>\n");

        sb.Append("\nCitoyens restants : <b>").Append(r.citizensLeft).Append("</b>\n");
        sb.Append(r.townFell
            ? "<color=#E0603C><b>La ville est tombée.</b></color>"
            : "Vos " + GameRules.ActionsPerDay + " actions sont rechargées. Un nouveau jour commence.");
        return sb.ToString();
    }

    private void NextReport()
    {
        if (pendingReports.Count == 0)
        {
            reportPanel.SetActive(false);
            UpdateDeadPanel();
            return;
        }
        var r = pendingReports.Dequeue();
        reportTitle.text = r[0];
        reportBody.text = r[1];
        reportPanel.SetActive(true);
    }

    //////////////////////////////////////////////////////////////////////////////////////
    // VILLE TOMBÉE
    //////////////////////////////////////////////////////////////////////////////////////

    private void BuildDeadPanel()
    {
        var overlay = Panel("Dead", safeRt, new Color(0.05f, 0.02f, 0.01f, 0.85f));
        deadPanel = overlay.gameObject;

        var title = MakeText(overlay, "VOTRE VILLE EST TOMBÉE", 80, palette["P_Red"], A(0.5f, 0.62f), Vector2.zero, new Vector2(1400f, 120f));
        AddShadow(title);
        MakeText(overlay, "Les morts errent désormais dans vos rues.", 34, palette["P_Tan"], A(0.5f, 0.52f), Vector2.zero, new Vector2(1200f, 60f), FontStyle.Italic);
        MakeButton(overlay, "Fonder une nouvelle ville", A(0.5f, 0.38f), Vector2.zero, ButtonBg, palette["P_DarkGreen"], () => gm.ResetTown(), 36);
    }

    private void UpdateDeadPanel()
    {
        bool show = gm.State != null && gm.State.dead && !reportPanel.activeSelf && hudPanel.activeSelf;
        deadPanel.SetActive(show);
    }

    //////////////////////////////////////////////////////////////////////////////////////
    // CHARGEMENT / TOAST
    //////////////////////////////////////////////////////////////////////////////////////

    private void BuildLoading()
    {
        var overlay = Panel("Loading", safeRt, P_Dim);
        loadingPanel = overlay.gameObject;
        var t = MakeText(overlay, "Connexion au serveur…", 44, palette["P_LightBone"], A(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 80f));
        AddShadow(t);
        loadingPanel.SetActive(false);
    }

    private void BuildToast()
    {
        var rt = NewRectTransform("Toast", safeRt);
        Place(rt, A(0.5f, 0f), new Vector2(0f, 190f), new Vector2(1100f, 110f));
        var bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = round;
        bg.type = Image.Type.Sliced;
        bg.color = WithAlpha(palette["P_VeryDarkBrown"], 0.95f);
        bg.raycastTarget = false;
        toastGroup = rt.gameObject.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;
        toastText = Label(rt, "", 26, palette["P_LightBone"], A(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1040f, 100f), TextAnchor.MiddleCenter, FontStyle.Normal, true);
        toastPanel = rt.gameObject;
        toastPanel.SetActive(false);
    }

    public void ShowToast(string message)
    {
        ShowToast(message, 3f);
    }

    public void ShowToast(string message, float duration)
    {
        if (string.IsNullOrEmpty(message)) return;
        toastText.text = message;
        toastUntil = Time.unscaledTime + duration;
        toastPanel.SetActive(true);
        toastPanel.transform.SetAsLastSibling();
    }

    private void UpdateToast()
    {
        if (!toastPanel.activeSelf) return;
        float left = toastUntil - Time.unscaledTime;
        toastGroup.alpha = Mathf.Clamp01(left / 0.4f);
        if (left <= 0f) toastPanel.SetActive(false);
    }

    //////////////////////////////////////////////////////////////////////////////////////
    //////////////////////////////////////////////////////////////////////////////////////

    #region Helper Functions

    /// <summary>
    /// Permet de créer le texte au complet
    /// </summary>
    private Text MakeText(Transform parent, string content, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, FontStyle style = FontStyle.Bold, TextAnchor align = TextAnchor.MiddleCenter)
    {
        // Création
        var rt = NewRectTransform("Text", parent);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;

        // Pimpage du texte
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    /// <summary>
    /// Comme MakeText, mais l'ancre sert aussi de pivot : avec A(0,1), pos est le décalage
    /// depuis le coin haut-gauche du parent. Plus simple pour aligner des listes.
    /// </summary>
    private Text Label(Transform parent, string content, int size, Color color, Vector2 anchorPivot, Vector2 pos, Vector2 box, TextAnchor align, FontStyle style = FontStyle.Bold, bool wrap = false)
    {
        var t = MakeText(parent, content, size, color, anchorPivot, pos, box, style, align);
        t.rectTransform.pivot = anchorPivot;
        t.rectTransform.anchoredPosition = pos;
        if (wrap) t.horizontalOverflow = HorizontalWrapMode.Wrap;
        return t;
    }

    /// <summary>
    /// Créer correctement un bouton placable
    /// </summary>
    private Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Color bg, Color textColor, UnityAction onClick, int fontSize, Vector2? padding = null)
    {
        Vector2 pad = padding ?? new Vector2(40f, 20f); // horizontal, vertical

        var rt = NewRectTransform(label + "Button", parent);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;

        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = round;
        img.type = Image.Type.Sliced;
        img.color = bg;

        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;

        var colors = b.colors;
        colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.45f);
        b.colors = colors;

        // Le layout group redimensionne le bouton selon son contenu (le texte) + padding
        var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset((int)pad.x, (int)pad.x, (int)pad.y, (int)pad.y);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var fitter = rt.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Le texte : il doit être un enfant "normal" (pas ancré sur une taille fixe)
        var textRt = NewRectTransform("Text", rt);
        var t = textRt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = label;
        t.fontSize = fontSize;
        t.fontStyle = FontStyle.Bold;
        t.color = textColor;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        // Le listener était commenté : sans lui, aucun bouton ne réagissait au clic.
        // b.onClick.AddListener(() => { AudioManager.Instance.PlayClick(); onClick(); });
        if (onClick != null) b.onClick.AddListener(onClick);
        return b;
    }

    /// <summary>
    /// Champ de saisie (pseudo) en UI legacy, construit par code
    /// </summary>
    private InputField MakeInput(Transform parent, string placeholder, Vector2 anchor, Vector2 size)
    {
        var rt = NewRectTransform("Input", parent);
        Place(rt, anchor, Vector2.zero, size);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;

        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = round;
        img.type = Image.Type.Sliced;
        img.color = new Color(1f, 1f, 1f, 0.9f);

        var textRt = NewRectTransform("Text", rt);
        Stretch(textRt);
        textRt.offsetMin = new Vector2(24f, 6f);
        textRt.offsetMax = new Vector2(-24f, -6f);
        var t = textRt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = 32;
        t.color = palette["P_DarkGreen"];
        t.alignment = TextAnchor.MiddleCenter;
        t.supportRichText = false;

        var phRt = NewRectTransform("Placeholder", rt);
        Stretch(phRt);
        phRt.offsetMin = textRt.offsetMin;
        phRt.offsetMax = textRt.offsetMax;
        var ph = phRt.gameObject.AddComponent<Text>();
        ph.font = font;
        ph.fontSize = 32;
        ph.fontStyle = FontStyle.Italic;
        ph.color = WithAlpha(palette["P_SoftGray"], 0.8f);
        ph.alignment = TextAnchor.MiddleCenter;
        ph.text = placeholder;

        var input = rt.gameObject.AddComponent<InputField>();
        input.targetGraphic = img;
        input.textComponent = t;
        input.placeholder = ph;
        input.characterLimit = 20;
        input.lineType = InputField.LineType.SingleLine;
        input.onEndEdit.AddListener(_ =>
        {
            // Entrée valide directement
            if (Input_SubmitPressed()) OnJoinClicked();
        });
        return input;
    }

    private static bool Input_SubmitPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var k = UnityEngine.InputSystem.Keyboard.current;
        return k != null && (k.enterKey.isPressed || k.numpadEnterKey.isPressed);
#else
        return Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
#endif
    }

    /// <summary>
    /// Image simple (icône, pastille…). L'ancre sert aussi de pivot.
    /// </summary>
    private Image MakeImage(Transform parent, Color color, Vector2 anchorPivot, Vector2 pos, Vector2 size, Sprite sprite = null)
    {
        var rt = NewRectTransform("Image", parent);
        Place(rt, anchorPivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        if (sprite == round) img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>
    /// Ajoute un texte d'info au survol (EventTrigger)
    /// </summary>
    private void AddHover(GameObject go, System.Func<string> info)
    {
        var trigger = go.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => panelInfo = info());
        var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => panelInfo = null);
        trigger.triggers.Add(enter);
        trigger.triggers.Add(exit);
    }

    /// <summary>
    /// Place un RectTransform : ancre = pivot, position et taille fixes
    /// </summary>
    private static void Place(RectTransform rt, Vector2 anchorPivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchorPivot;
        rt.anchorMax = anchorPivot;
        rt.pivot = anchorPivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    /// <summary>
    /// Permet de return un RectTransform
    /// </summary>
    private RectTransform NewRectTransform(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    /// <summary>
    /// Set le panel de la bonne manière
    /// </summary>
    private RectTransform Panel(string name, Transform parent, Color bg)
    {
        var rt = NewRectTransform(name, parent);
        Stretch(rt);

        if (bg.a > 0f)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bg;
        }

        return rt;
    }

    /// <summary>
    /// Visuel petit et rapide pour créer des Vector2 à base de 2 Floats
    /// </summary>
    static Vector2 A(float x, float y) { return new Vector2(x, y); }

    static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    /// <summary>"3:05:09" ou "4:12"</summary>
    static string FormatDuration(long ms)
    {
        long total = (ms + 999) / 1000;
        long h = total / 3600, m = (total / 60) % 60, s = total % 60;
        return h > 0 ? string.Format("{0}:{1:00}:{2:00}", h, m, s) : string.Format("{0}:{1:00}", m, s);
    }

    /// <summary>
    /// Defini la Safe Area, là où le UI pourra être placé
    /// </summary>
    private void ApplySafeArea(RectTransform rt)
    {
        Rect safeArea = Screen.safeArea;
        if (Screen.width <= 0 || Screen.height <= 0) return;
        Vector2 min = safeArea.position;
        Vector2 max = safeArea.position + safeArea.size;
        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Fonction trouvé sur internet pour faire des beaux sprites rond adaptatifs ;-; personne n'est parfait hein ;-;
    /// </summary>
    private static Sprite MakeRoundedSprite()
    {
        const int size = 64;
        const int r = 24;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(r - x, 0, x - (size - 1 - r));
                float dy = Mathf.Max(r - y, 0, y - (size - 1 - r));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
    }

    /// <summary>
    /// Stretch au maximum le rectTransform envoyé
    /// </summary>
    private void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Vient ajouter des ombres aux textes, juste avec le component Shadow ;-;
    /// </summary>
    private void AddShadow(Text t)
    {
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.25f);
        s.effectDistance = new Vector2(4f, -4f);
    }

    /// <summary>
    /// Set à charger la font correctement
    /// </summary>
    private static Font GetFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }

    #endregion
}
