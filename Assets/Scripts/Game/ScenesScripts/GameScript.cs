using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEditor.PlayerSettings;


public class GameScript : MonoBehaviour
{
    private const float VillageSize = 41f;
    private const string EmptyBuildName = "A_Empty";
    private const string HomeBuildName = "B_Home";

    [SerializeField] private Camera camera;
    [SerializeField] private RectTransform rtVillage;
    [SerializeField] private RectTransform rtVillageOutside;

    [Header("Build buttons")]
    [SerializeField] private BuildButton buildButtonPrefab;
    [SerializeField] private RectTransform buildButtonsContainer;

    [Header("Resources UI (textes dans Builds)")]
    [SerializeField] private TMP_Text woodText;
    [SerializeField] private TMP_Text stoneText;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text foodText;

    // [HTTP] Référence vers le script de requêtes du village (WebService/Village/HttpScriptVillage.cs).
    // Attention : la classe s'appelle "HttpScript" alors que le fichier s'appelle "HttpScriptVillage" ;
    // Unity refuse d'ajouter un MonoBehaviour dont le nom ne correspond pas au fichier.
    // Il faudra que l'équipe WebService renomme l'un des deux, puis décommenter :
    // [SerializeField] private HttpScript httpVillage;

    private GameObject[,] villageGrid;
    private bool[,] occupiedGrid;
    // Camera is squared
    private float cameraOrthoSize = 0f;
    private Vector3 cameraOffset = Vector3.zero;
    private Vector3 villageOffset = Vector3.zero;
    private List<GameObject> builds;
    private readonly Dictionary<ResourcesType, int> resources = new Dictionary<ResourcesType, int>();

    // Case sélectionnée dans le village
    private bool isSelected = false;
    private Vector2Int selectedSlot = Vector2Int.zero;
    private GameObject selectionMarker;

    // Building choisi dans la barre du bas
    private BuildButton selectedButton;
    private readonly List<BuildButton> buildButtons = new List<BuildButton>();

    private Canvas uiCanvas;
    private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

    private void Awake()
    {
        villageOffset = ((Vector3.right + Vector3.forward) * VillageSize);
        cameraOrthoSize = camera.orthographicSize;
        camera.transform.position = (Vector3.up * 5f) + villageOffset;

        uiCanvas = rtVillage.GetComponentInParent<Canvas>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    // (dans Start et non Awake : ColorManager.Instance est garanti d'exister ici)
    void Start()
    {
        LoadBuilds();
        BuildVillage(VillageSize);

        // ===================================================================================
        // [HTTP] TROU 1 — Charger le village du joueur depuis le serveur
        // -----------------------------------------------------------------------------------
        // Ce qui existe côté WebService :
        //   - Il n'y a PAS encore de requête "GetVillage" / "GetBuildings" (que des POST/PUT).
        //   - StatsManager.LoadGameStats() est déjà prévu pour remplir villageStats + buildingStats
        //     (c'est lui qui fera la requête, voir TROU dans StatsManager.cs).
        //   - StatsManager.GetBuildings() renvoie pour l'instant un faux village (FakeVillage).
        //
        // À brancher quand la route existera :
        //   StatsManager.Instance.LoadGameStats();
        //   PlaceBuildingsFromServer(StatsManager.Instance.GetBuildings());
        //
        // PlaceBuildingsFromServer() est déjà écrite plus bas : elle pose chaque BuildingDto
        // (Type -> prefab, positionX/positionY -> case de la grille) SANS renvoyer de POST.
        // ===================================================================================

        resources[ResourcesType.Wood] = 150;
        resources[ResourcesType.Stone] = 150;
        resources[ResourcesType.Gold] = 150;

        CreateSelectionMarker();
        CreateBuildButtons();
        RefreshResourcesUI();
    }

    // Update is called once per frame
    void Update()
    {
        if (villageGrid == null) return;

        // Clic droit : on annule la sélection (case et building)
        if (Mouse.current != null && Mouse.current.rightButton.wasReleasedThisFrame)
        {
            ClearSelection();
            return;
        }

        // Clic gauche ou toucher (Pointer couvre la souris et l'écran tactile)
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasReleasedThisFrame) return;

        Vector2 mousePos = pointer.position.ReadValue();

        // Les clics sur les boutons / la barre de builds sont gérés par l'UI
        if (IsPointerOverInteractiveUI(mousePos)) return;

        if (!RectangleContainsScreenPoint(rtVillageOutside, mousePos)) return;

        if (TryGetTileFromScreen(mousePos, out Vector2Int tile))
        {
            OnTileClicked(tile);
        }
        else
        {
            DeselectTile();
        }

        for (int x = 0; x < villageGrid.Length; x++)
        {
            for (int z = 0; z < villageGrid.GetLength(x); z++)
            {
                if (villageGrid[x, z].GetComponent<Build>().lifePoint <= 0)
                {
                    GameObject temp = villageGrid[x, z];
                    GameObject emptyPrefab = builds.Find(b => b.name == EmptyBuildName);
                    GameObject temptemp = Instantiate(emptyPrefab, new Vector3(cameraOffset.x + x, 0f, cameraOffset.y + z), Quaternion.identity, transform);
                    temptemp.name = $"A_Empty_{x}_{z}";
                    villageGrid[x, z] = temptemp;
                    Destroy(temp);
                }
            }
        }
    }

    #region Clicks

    private void OnTileClicked(Vector2Int _tile)
    {
        // Un building est déjà choisi : on le pose directement sur la case cliquée
        if (selectedButton != null)
        {
            TryPlaceBuild(selectedButton.BuildPrefab, _tile);
            return;
        }

        // Sinon on sélectionne la case (re-cliquer dessus la désélectionne)
        if (isSelected && selectedSlot == _tile)
        {
            DeselectTile();
        }
        else
        {
            SelectTile(_tile);
        }
    }

    private void OnBuildButtonClicked(BuildButton _button)
    {
        // Une case est déjà sélectionnée : on y construit le building du bouton
        if (isSelected)
        {
            TryPlaceBuild(_button.BuildPrefab, selectedSlot);
            DeselectTile();
            return;
        }

        // Sinon le bouton devient le building actif (re-cliquer dessus l'annule)
        SelectButton(selectedButton == _button ? null : _button);
    }

    private void SelectTile(Vector2Int _tile)
    {
        isSelected = true;
        selectedSlot = _tile;

        selectionMarker.transform.position = GetTilePosition(_tile.x, _tile.y);
        selectionMarker.SetActive(true);
    }

    private void DeselectTile()
    {
        isSelected = false;
        if (selectionMarker) selectionMarker.SetActive(false);
    }

    private void SelectButton(BuildButton _button)
    {
        selectedButton = _button;
        foreach (BuildButton button in buildButtons)
        {
            button.SetSelected(button == selectedButton);
        }
    }

    private void ClearSelection()
    {
        DeselectTile();
        SelectButton(null);
    }

    #endregion

    #region Placement

    private bool TryPlaceBuild(GameObject _buildPrefab, Vector2Int _tile)
    {
        if (_buildPrefab == null || !IsInsideVillage(_tile)) return false;

        if (occupiedGrid[_tile.x, _tile.y])
        {
            Debug.Log($"La case ({_tile.x}, {_tile.y}) est déjà occupée.");
            return false;
        }

        // Coût du building : on vérifie qu'on a les ressources AVANT de poser quoi que ce soit
        BuildCost cost = _buildPrefab.GetComponent<BuildCost>();
        if (cost != null && !cost.CanAfford(resources))
        {
            Debug.Log($"Pas assez de ressources pour construire {BuildButton.GetDisplayName(_buildPrefab.name)} ({cost.GetCostText()}).");
            return false;
        }

        // ===================================================================================
        // [HTTP] TROU 2 — Enregistrer le building sur le serveur
        // -----------------------------------------------------------------------------------
        // Fonction WebService : HttpScript.PostBuilding(BatType type, int hp, int posX, int posY)
        //   (classe "HttpScript" dans WebService/Village/HttpScriptVillage.cs)
        //   -> POST "PostBuilding" avec un BuildingDto { IdVillage, Type, hp, positionX, positionY }
        //
        // À brancher :
        //   BatType type = GetBatType(_buildPrefab.name);
        //   httpVillage.PostBuilding(type, /* hp */ 100, _tile.x, _tile.y);
        //
        // À savoir avant de brancher :
        //   - positionX = _tile.x et positionY = _tile.y (la grille est en X/Z côté Unity).
        //   - PostBuilding utilise "currentVillageId", qui n'est encore rempli nulle part :
        //     il faudra que PostVillage / le login le renseignent, sinon IdVillage = 0.
        //   - Aucune valeur de hp n'existe côté jeu pour l'instant (100 = valeur d'exemple).
        //   - SendToWebService est synchrone : le jeu se fige pendant la requête.
        //   - Si le serveur doit pouvoir refuser la construction, faire la requête AVANT
        //     PlaceBuildAt() et ne poser le building que si elle réussit.
        // ===================================================================================

        // On paie puis on pose le building
        if (cost != null) cost.TryPay(resources);
        PlaceBuildAt(_buildPrefab, _tile);
        RefreshResourcesUI();
        return true;
    }

    // Met à jour l'UI liée aux ressources : textes Wood/Stone/Gold/Food
    // et couleur du prix de chaque bouton (à rappeler à chaque fois que les ressources changent)
    private void RefreshResourcesUI()
    {
        RefreshResourceTexts();

        foreach (BuildButton button in buildButtons)
        {
            button.RefreshAffordable(resources);
        }
    }

    private void RefreshResourceTexts()
    {
        SetResourceText(woodText, ResourcesType.Wood);
        SetResourceText(stoneText, ResourcesType.Stone);
        SetResourceText(goldText, ResourcesType.Gold);
        SetResourceText(foodText, ResourcesType.Food);
    }

    private void SetResourceText(TMP_Text _text, ResourcesType _type)
    {
        if (!_text) return;

        resources.TryGetValue(_type, out int amount);
        _text.text = $"{_type} : {amount}";
    }

    // Pose visuellement le building sur la case (aucune requête ici)
    private void PlaceBuildAt(GameObject _buildPrefab, Vector2Int _tile)
    {
        // On remplace la case vide par le building
        Destroy(villageGrid[_tile.x, _tile.y]);

        GameObject build = Instantiate(_buildPrefab, GetTilePosition(_tile.x, _tile.y), Quaternion.identity, transform);
        build.name = $"{_buildPrefab.name}_{_tile.x}_{_tile.y}";

        villageGrid[_tile.x, _tile.y] = build;
        occupiedGrid[_tile.x, _tile.y] = true;
    }

    private Vector3 GetTilePosition(int _x, int _z)
    {
        int half = villageGrid.GetLength(0) / 2;
        return new Vector3(villageOffset.x + (_x - half), 0f, villageOffset.z + (_z - half));
    }

    private bool IsInsideVillage(Vector2Int _tile)
    {
        int size = villageGrid.GetLength(0);
        return _tile.x >= 0 && _tile.x < size && _tile.y >= 0 && _tile.y < size;
    }

    #endregion

    #region WebService (préparé pour les requêtes HTTP)

    // Correspondance prefab <-> BatType (enum défini dans WebService/Building/BuildingDto.cs).
    // BatType ne connaît que House, Shop, Defense et Castle : Forge et Chapel n'ont pas
    // encore de valeur côté serveur et renvoient None (à ajouter dans l'enum par l'équipe WebService).
    public static BatType GetBatType(string _prefabName)
    {
        switch (_prefabName)
        {
            case HomeBuildName: return BatType.House;
            case "C_Shop": return BatType.Shop;
            case "D_Tower": return BatType.Defense;
            default: return BatType.None; // E_Forge, F_Chapel, A_Empty...
        }
    }

    private GameObject GetBuildPrefab(BatType _type)
    {
        switch (_type)
        {
            case BatType.House: return builds.Find(b => b.name == HomeBuildName);
            case BatType.Shop: return builds.Find(b => b.name == "C_Shop");
            case BatType.Defense: return builds.Find(b => b.name == "D_Tower");
            default: return null; // BatType.Castle : pas encore de prefab
        }
    }

    // Pose les buildings reçus du serveur (voir TROU 1). N'envoie aucune requête.
    private void PlaceBuildingsFromServer(List<BuildingDto> _buildings)
    {
        if (_buildings == null) return;

        foreach (BuildingDto dto in _buildings)
        {
            GameObject prefab = GetBuildPrefab(dto.Type);
            Vector2Int tile = new Vector2Int(dto.positionX, dto.positionY);

            if (prefab == null || !IsInsideVillage(tile) || occupiedGrid[tile.x, tile.y])
            {
                Debug.LogWarning($"Building {dto.Id} ignoré (type {dto.Type}, case {tile}).");
                continue;
            }

            PlaceBuildAt(prefab, tile);
        }
    }

    #endregion

    #region Screen -> Village

    private bool TryGetTileFromScreen(Vector2 _screenPos, out Vector2Int _tile)
    {
        _tile = Vector2Int.zero;

        if (!RectangleContainsScreenPoint(rtVillage, _screenPos)) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rtVillage, _screenPos, GetUiCamera(), out Vector2 localPoint)) return false;

        // Position du clic dans l'image, de 0 à 1 sur chaque axe
        Rect r = rtVillage.rect;
        float u = (localPoint.x - r.x) / r.width;
        float v = (localPoint.y - r.y) / r.height;

        // Caméra carrée : elle voit 2 * orthoSize unités en largeur comme en hauteur
        Vector3 camCenter = villageOffset + cameraOffset;
        float worldX = camCenter.x + (u - 0.5f) * 2f * cameraOrthoSize;
        float worldZ = camCenter.z + (v - 0.5f) * 2f * cameraOrthoSize;

        // Bord bas-gauche du village = centre - taille / 2, puis chaque case fait 1 unité
        _tile = new Vector2Int(
            Mathf.FloorToInt(worldX - (villageOffset.x - VillageSize * 0.5f)),
            Mathf.FloorToInt(worldZ - (villageOffset.z - VillageSize * 0.5f)));

        return IsInsideVillage(_tile);
    }

    private bool RectangleContainsScreenPoint(RectTransform _rect, Vector2 _screenPos)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(_rect, _screenPos, GetUiCamera());
    }

    // En Screen Space - Overlay, l'UI n'a pas de caméra : il faut passer null
    private Camera GetUiCamera()
    {
        if (uiCanvas == null || uiCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return uiCanvas.worldCamera;
    }

    private bool IsPointerOverInteractiveUI(Vector2 _screenPos)
    {
        if (EventSystem.current == null) return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current) { position = _screenPos };
        uiRaycastResults.Clear();
        EventSystem.current.RaycastAll(eventData, uiRaycastResults);

        foreach (RaycastResult result in uiRaycastResults)
        {
            if (result.gameObject.GetComponentInParent<Selectable>() != null) return true;
            if (result.gameObject.GetComponentInParent<ScrollRect>() != null) return true;
        }
        return false;
    }

    #endregion

    #region Setup

    void BuildVillage(float _villageSize)
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.localScale = new Vector3(villageOffset.x, 0.1f, villageOffset.z);
        ground.transform.position = villageOffset;
        ground.transform.GetComponent<Renderer>().material.color = ColorManager.Instance.GetColor("P_DarkBrown");

        int size = Mathf.RoundToInt(_villageSize);
        villageGrid = new GameObject[size, size];
        occupiedGrid = new bool[size, size];

        GameObject emptyPrefab = builds.Find(b => b.name == EmptyBuildName);
        GameObject homePrefab = builds.Find(b => b.name == HomeBuildName);
        if (emptyPrefab == null || homePrefab == null)
        {
            Debug.LogError($"{EmptyBuildName} ou {HomeBuildName} introuvable dans Resources/Builds");
            return;
        }

        // half = 20 : l'index [20,20] est au centre du village
        int half = size / 2;
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                Vector3 pos = GetTilePosition(x, z);
                GameObject tile;

                if (x == z && x == half)
                {
                    tile = Instantiate(homePrefab, pos, Quaternion.identity, transform);
                    tile.name = $"A_Home_{x}_{z}";
                    occupiedGrid[x, z] = true;
                }
                else
                {
                    tile = Instantiate(emptyPrefab, pos, Quaternion.identity, transform);
                    tile.name = $"A_Empty_{x}_{z}";
                }

                villageGrid[x, z] = tile;
            }
        }
    }

    private void CreateBuildButtons()
    {
        if (buildButtonPrefab == null || buildButtonsContainer == null)
        {
            Debug.LogError("GameScript : buildButtonPrefab ou buildButtonsContainer n'est pas assigné.");
            return;
        }

        // On repart d'une barre vide (au cas où des boutons de test traînent dans la scène)
        foreach (BuildButton existing in buildButtonsContainer.GetComponentsInChildren<BuildButton>(true))
        {
            Destroy(existing.gameObject);
        }

        // Un bouton par building, A_Empty mis à part (ce n'est pas un building)
        foreach (GameObject build in builds.Where(b => b.name != EmptyBuildName).OrderBy(b => b.name))
        {
            BuildButton button = Instantiate(buildButtonPrefab, buildButtonsContainer);
            button.Setup(build, OnBuildButtonClicked);
            buildButtons.Add(button);
        }
    }

    // Cadre jaune autour de la case sélectionnée
    private void CreateSelectionMarker()
    {
        selectionMarker = new GameObject("SelectionMarker");
        selectionMarker.transform.SetParent(transform, false);

        const float thickness = 0.08f;
        const float height = 0.15f;
        Vector3[] positions =
        {
            new Vector3(0f, height * 0.5f, 0.5f - thickness * 0.5f),
            new Vector3(0f, height * 0.5f, -0.5f + thickness * 0.5f),
            new Vector3(0.5f - thickness * 0.5f, height * 0.5f, 0f),
            new Vector3(-0.5f + thickness * 0.5f, height * 0.5f, 0f),
        };
        Vector3[] scales =
        {
            new Vector3(1f, height, thickness),
            new Vector3(1f, height, thickness),
            new Vector3(thickness, height, 1f),
            new Vector3(thickness, height, 1f),
        };

        Color color = ColorManager.Instance.GetColor("P_Yellow");
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<Collider>());
            bar.name = $"Bar_{i}";
            bar.transform.SetParent(selectionMarker.transform, false);
            bar.transform.localPosition = positions[i];
            bar.transform.localScale = scales[i];
            bar.GetComponent<Renderer>().material.color = color;
        }

        selectionMarker.SetActive(false);
    }

    private void LoadBuilds()
    {
        builds = new List<GameObject>(Resources.LoadAll<GameObject>("Builds"));
    }

    #endregion
}
