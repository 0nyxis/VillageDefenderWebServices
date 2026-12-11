using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Le village vu du dessus : grille de cases (plan XY, caméra orthographique regardant +Z),
/// bâtiments, aperçu de placement et teinte jour → nuit.
/// </summary>
public class VillageView : MonoBehaviour
{
    const int OrderTile = 0, OrderBuilding = 10, OrderGhost = 20, OrderHover = 30;

    static readonly Color DayBg = new Color(0.55f, 0.45f, 0.30f);    // désert de l'Outre-Monde
    static readonly Color DuskBg = new Color(0.33f, 0.14f, 0.08f);
    static readonly Color DeadBg = new Color(0.12f, 0.11f, 0.10f);
    static readonly Color ValidColor = new Color(0.45f, 1f, 0.45f, 0.95f);
    static readonly Color InvalidColor = new Color(1f, 0.3f, 0.25f, 0.95f);

    private GameManager gm;
    private UiManager ui;
    private Camera cam;

    private Transform tilesRoot, buildingsRoot;
    private SpriteRenderer hover, ghost;
    private readonly List<SpriteRenderer> tileRenderers = new List<SpriteRenderer>();
    private readonly Dictionary<string, SpriteRenderer> buildingRenderers = new Dictionary<string, SpriteRenderer>();
    private readonly Dictionary<string, float> spawnTimes = new Dictionary<string, float>();
    private int builtWidth = -1, builtHeight = -1;

    private BuildingDef placing;

    public BuildingDef Placing { get { return placing; } }

    public void Init(GameManager manager, UiManager uiManager)
    {
        gm = manager;
        ui = uiManager;

        SetupCamera();

        tilesRoot = new GameObject("Tiles").transform;
        tilesRoot.SetParent(transform, false);
        buildingsRoot = new GameObject("Buildings").transform;
        buildingsRoot.SetParent(transform, false);

        hover = NewRenderer("Hover", transform, BuildingArt.Frame(), OrderHover);
        ghost = NewRenderer("Ghost", transform, null, OrderGhost);
        hover.enabled = ghost.enabled = false;

        gm.OnStateChanged += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        if (gm != null) gm.OnStateChanged -= Refresh;
    }

    // ── Construction de la scène ────────────────────────────────────────────

    private void SetupCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = DayBg;
        cam.transform.rotation = Quaternion.identity;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
    }

    private void Refresh()
    {
        var s = gm.State;
        if (s == null) return;

        if (s.gridWidth != builtWidth || s.gridHeight != builtHeight) BuildGrid(s.gridWidth, s.gridHeight);

        // Synchronise les bâtiments affichés avec l'état serveur
        var seen = new HashSet<string>();
        foreach (var b in s.buildings)
        {
            string key = b.x + "_" + b.y + "_" + b.id;
            seen.Add(key);
            if (buildingRenderers.ContainsKey(key)) continue;

            var r = NewRenderer(GameDatabase.GetBuilding(b.id)?.name ?? b.id, buildingsRoot, BuildingArt.Get(b.id), OrderBuilding);
            r.transform.localPosition = CellCenter(b.x, b.y);
            buildingRenderers[key] = r;
            spawnTimes[key] = Time.unscaledTime;
        }

        var toRemove = new List<string>();
        foreach (var kv in buildingRenderers) if (!seen.Contains(kv.Key)) toRemove.Add(kv.Key);
        foreach (var key in toRemove)
        {
            Destroy(buildingRenderers[key].gameObject);
            buildingRenderers.Remove(key);
            spawnTimes.Remove(key);
        }
    }

    private void BuildGrid(int w, int h)
    {
        foreach (var t in tileRenderers) Destroy(t.gameObject);
        tileRenderers.Clear();

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var r = NewRenderer("Tile " + x + "," + y, tilesRoot, BuildingArt.Tile((x * 7 + y * 3) % 2), OrderTile);
                r.transform.localPosition = CellCenter(x, y);
                tileRenderers.Add(r);
            }
        builtWidth = w;
        builtHeight = h;
    }

    private SpriteRenderer NewRenderer(string name, Transform parent, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = order;
        return r;
    }

    private static Vector3 CellCenter(int x, int y)
    {
        return new Vector3(x + 0.5f, y + 0.5f, 0f);
    }

    // ── Placement ───────────────────────────────────────────────────────────

    public void SetPlacement(BuildingDef def)
    {
        placing = def;
        ghost.sprite = def != null ? BuildingArt.Get(def.id) : null;
    }

    // ── Boucle ──────────────────────────────────────────────────────────────

    private void Update()
    {
        var s = gm.State;
        if (s == null) return;

        FitCamera(s);
        UpdateBackground(s);
        AnimateSpawns();
        HandlePointer(s);
    }

    /// <summary>Cadre la grille dans la zone libre de l'UI (entre les barres et le panneau de droite).</summary>
    private void FitCamera(TownState s)
    {
        Rect area = ui.GetViewAreaScreenRect();
        if (area.width < 10f || area.height < 10f) area = new Rect(0, 0, Screen.width, Screen.height);

        float worldW = s.gridWidth + 1f;
        float worldH = s.gridHeight + 1f;
        float unitsPerPixel = Mathf.Max(worldW / area.width, worldH / area.height);

        cam.orthographicSize = unitsPerPixel * Screen.height * 0.5f;
        Vector2 gridCenter = new Vector2(s.gridWidth * 0.5f, s.gridHeight * 0.5f);
        Vector2 offset = (area.center - new Vector2(Screen.width, Screen.height) * 0.5f) * unitsPerPixel;
        cam.transform.position = new Vector3(gridCenter.x - offset.x, gridCenter.y - offset.y, -10f);
    }

    /// <summary>Le ciel s'assombrit à l'approche de la horde.</summary>
    private void UpdateBackground(TownState s)
    {
        if (s.dead) { cam.backgroundColor = DeadBg; return; }
        float t = Mathf.Pow(gm.DayProgress, 3f);
        cam.backgroundColor = Color.Lerp(DayBg, DuskBg, t);

        Color tint = Color.Lerp(Color.white, new Color(0.75f, 0.62f, 0.6f), t);
        foreach (var r in tileRenderers) r.color = tint;
    }

    private void AnimateSpawns()
    {
        foreach (var kv in buildingRenderers)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - spawnTimes[kv.Key]) / 0.25f);
            float scale = Mathf.Lerp(0.5f, 1f, 1f - (1f - t) * (1f - t));
            kv.Value.transform.localScale = Vector3.one * scale;
        }
    }

    private void HandlePointer(TownState s)
    {
        if (InputHelper.CancelDown || InputHelper.SecondaryDown) ui.CancelPlacement();

        bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        Vector3 world = cam.ScreenToWorldPoint(InputHelper.PointerPosition);
        int x = Mathf.FloorToInt(world.x);
        int y = Mathf.FloorToInt(world.y);
        bool inGrid = !overUi && x >= 0 && y >= 0 && x < s.gridWidth && y < s.gridHeight && !ui.IsModalOpen;

        hover.enabled = inGrid;
        ghost.enabled = inGrid && placing != null;
        if (!inGrid) { ui.SetWorldInfo(null); return; }

        Vector3 pos = CellCenter(x, y);
        hover.transform.localPosition = pos;
        ghost.transform.localPosition = pos;

        var existing = s.GetAt(x, y);

        if (placing != null)
        {
            bool valid = existing == null && !s.dead;
            hover.color = valid ? ValidColor : InvalidColor;
            ghost.color = valid ? new Color(1f, 1f, 1f, 0.65f) : new Color(1f, 0.5f, 0.5f, 0.45f);
            ui.SetWorldInfo(null);

            if (InputHelper.PrimaryDown && valid) gm.Build(placing.id, x, y);
            return;
        }

        hover.color = new Color(1f, 1f, 1f, 0.5f);
        if (existing != null)
        {
            var def = GameDatabase.GetBuilding(existing.id);
            ui.SetWorldInfo(def != null ? UiManager.DescribeBuilding(def) : existing.id);
        }
        else ui.SetWorldInfo(null);
    }
}
