using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

    [SerializeField] private HttpScriptVillage httpVillage;
    [SerializeField] private HttpScriptBuilding httpBuilding;
    [SerializeField] private HttpScriptResource httpResource;
    [SerializeField] private HordeManager hordeMng;
    private readonly Dictionary<Vector2Int, BuildingDto> serverBuildingsByTile = new Dictionary<Vector2Int, BuildingDto>();

    private GameObject[,] villageGrid;
    private bool[,] occupiedGrid;
    // Camera is squared
    private float cameraOrthoSize = 0f;
    private Vector3 cameraOffset = Vector3.zero;
    private Vector3 villageOffset = Vector3.zero;


    // TODO MAYBE REMOVE
    //private List<GameObject> builds;
    [SerializeField] private List<GameObject> builds;
    private readonly Dictionary<ResourcesType, int> resources = new Dictionary<ResourcesType, int>();

    // Case sélectionnée dans le village
    private bool isSelected = false;
    private Vector2Int selectedSlot = Vector2Int.zero;
    private GameObject selectionMarker;

    // Building choisi dans la barre du bas
    private BuildButton selectedButton;
    private readonly List<BuildButton> buildButtons = new List<BuildButton>();

    [SerializeField] private Canvas uiCanvas;
    private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>();

    [SerializeField] private GameObject cube;

    private void Awake()
    {
        // No Alan
    }

    // (dans Start et non Awake : ColorManager.Instance est garanti d'exister ici)
    void Start()
    {
        villageOffset = ((Vector3.right + Vector3.forward) * VillageSize);
        cameraOrthoSize = camera.orthographicSize;
        camera.transform.position = (Vector3.up * 5f) + villageOffset;

        LoadBuilds();
        BuildVillage(VillageSize);

        if (StatsManager.Instance != null && httpBuilding != null && httpVillage != null)
        {
            StatsManager.Instance.LoadGameStats(httpBuilding, httpVillage);
            PlaceBuildingsFromServer(StatsManager.Instance.GetBuildings());

            // TODO resource load
            if (httpResource != null)
            {
                Array allResources = Enum.GetValues(typeof(ResourcesType));

                foreach (ResourcesType rsrc in allResources)
                {
                    int plrRsrc = httpResource.GetPlayerResource(StatsManager.Instance.CurrentPlayer.Id, rsrc);
                    if (plrRsrc != -1)
                    {
                        resources[rsrc] = plrRsrc;
                    }
                    else
                    {
                        httpResource.AddPlayerResource(StatsManager.Instance.CurrentPlayer.Id, rsrc, 150);
                        resources[rsrc] = 150;
                    }
                }
            }
        }

        CreateSelectionMarker();
        CreateBuildButtons();
        RefreshResourcesUI();

        Debug.Log($"[GAME] StatsManager={StatsManager.Instance != null}, httpVillage={httpVillage != null}, VillageId={(StatsManager.Instance != null ? StatsManager.Instance.CurrentVillageId : 0)}");

    }

    void Update()
    {
        if (hordeMng.IsWaveOver() && !hordeMng.hasEndWaveProcessed)
        {
            RandRessources();
        }

        if (villageGrid == null) return;

        for (int x = 0; x < villageGrid.GetLength(0); x++)
        {
            for (int z = 0; z < villageGrid.GetLength(1); z++)
            {
                Build buildComp = villageGrid[x, z].GetComponent<Build>();
                if (buildComp == null) continue;

                Vector2Int tiles = new Vector2Int(x, z);

                if (buildComp.lifePoint <= 0 && occupiedGrid[x, z])
                {
                    if (serverBuildingsByTile.TryGetValue(tiles, out BuildingDto deadDto))
                    {
                        if (httpBuilding != null)
                        {
                            httpBuilding.DeleteBuilding((int)deadDto.Id);
                        }
                        serverBuildingsByTile.Remove(tiles);
                    }

                    GameObject temp = villageGrid[x, z];
                    GameObject emptyPrefab = builds.Find(b => b.name == EmptyBuildName);
                    GameObject temptemp = Instantiate(emptyPrefab, GetTilePosition(x, z), Quaternion.identity, transform);
                    temptemp.name = $"A_Empty_{x}_{z}";
                    villageGrid[x, z] = temptemp;
                    occupiedGrid[x, z] = false;
                    Destroy(temp);
                }
                else if (serverBuildingsByTile.TryGetValue(tiles, out BuildingDto aliveDto) && aliveDto.hp != buildComp.lifePoint)
                {
                    int newHp = Mathf.Max(0, buildComp.lifePoint);
                    aliveDto.hp = newHp;
                    if (httpBuilding != null)
                    {
                        httpBuilding.UpdateBuildingHp(aliveDto, newHp);
                    }
                }
            }
        }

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

        
    }

    public void RandRessources()
    {
        int randWood = UnityEngine.Random.Range(5, 20);
        int randStone = UnityEngine.Random.Range(5, 20);
        int randGold = UnityEngine.Random.Range(5, 20);

        resources[ResourcesType.Wood] += randWood;
        resources[ResourcesType.Stone] += randStone;
        resources[ResourcesType.Gold] += randGold;

        UpdateRessources();
        RefreshResourcesUI();

        hordeMng.hasEndWaveProcessed = true;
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

        BatType type = GetBatType(_buildPrefab.name);
        int initialHp = _buildPrefab.GetComponent<Build>() != null ? _buildPrefab.GetComponent<Build>().lifePoint : 100;

        if (httpBuilding != null && httpVillage != null && StatsManager.Instance != null && type != BatType.None)
        {
            httpBuilding.PostBuilding(StatsManager.Instance.CurrentVillageId, type, initialHp, _tile.x, _tile.y);

            StatsManager.Instance.LoadGameStats(httpBuilding, httpVillage);
            BuildingDto createdDto = StatsManager.Instance.GetBuildings().Find(b => b.positionX == _tile.x && b.positionY == _tile.y);
            if (createdDto != null)
            {
                serverBuildingsByTile[_tile] = createdDto;
            }
        }

        // On paie puis on pose le building
        if (cost != null)
        {
            cost.TryPay(resources);

            UpdateRessources();
        }
        PlaceBuildAt(_buildPrefab, _tile);
        RefreshResourcesUI();
        return true;
    }

    private void UpdateRessources()
    {
        if (httpResource != null)
        {
            Array allResources = Enum.GetValues(typeof(ResourcesType));

            foreach (ResourcesType rsrc in allResources)
            {
                if (httpResource.UpdatePlayerResource(StatsManager.Instance.CurrentPlayer.Id, rsrc, resources[rsrc]) != 1)
                {
                    Debug.Log("Could not save player resources.");
                }
            }
        }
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
        _text.text = $" : {amount}";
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
            case "E_Forge": return BatType.Forge;
            case "F_Chapel": return BatType.Chapel;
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
            case BatType.Forge: return builds.Find(b => b.name == "E_Forge");
            case BatType.Chapel: return builds.Find(b => b.name == "F_Chapel");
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

            Build placedBuild = villageGrid[tile.x, tile.y].GetComponent<Build>();
            if (placedBuild != null)
            {
                placedBuild.lifePoint = dto.hp;
            }
            serverBuildingsByTile[tile] = dto;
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

    // Retourne le Build le plus proche de "from", ou null si aucun n'existe
    public Build GetClosestBuild(Vector2Int from)
    {
        return GetClosestBuild(from, out _);
    }

    // Même chose, mais renvoie aussi sa position dans villageGrid via "buildPos" (valeur de retour à mettre dans l'appel avec 'out')
    // buildPos vaut (-1, -1) si aucun Build n'est trouvé (et ui)
    public Build GetClosestBuild(Vector2Int from, out Vector2Int buildPos)
    {
        Build closest = null;
        buildPos = new Vector2Int(-1, -1);
        int bestDist = int.MaxValue;

        int sizeX = villageGrid.GetLength(0);
        int sizeZ = villageGrid.GetLength(1);

        for (int x = 0; x < sizeX; x++)
        {
            for (int z = 0; z < sizeZ; z++)
            {
                GameObject go = villageGrid[x, z];
                if (go == null || !go.TryGetComponent(out Build build))
                    continue;

                Vector2Int pos = Vector2Int.RoundToInt(new Vector2(go.transform.position.x, go.transform.position.z));
                int dist = (pos - from).sqrMagnitude;

                // "<" strict : à égalité de distance, on garde le premier trouvé
                if (dist < bestDist)
                {
                    bestDist = dist;
                    closest = build;
                    buildPos = pos;
                }
            }
        }

        return closest;
    }

    void BuildVillage(float _villageSize)
    {
        GameObject ground = Instantiate(cube);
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
        //TODO MAYBE REMOVE
        //builds = new List<GameObject>(Resources.LoadAll<GameObject>("Builds"));
    }

    #endregion
}
