using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class BuildButton : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;
    [Tooltip("Texte du prix. S'il n'est pas assigné, il est créé au chargement à partir de 'label'.")]
    [SerializeField] private TMP_Text costLabel;

    private static readonly Color AffordableColor = new Color(0.196f, 0.196f, 0.196f, 1f);
    private static readonly Color TooExpensiveColor = new Color(0.75f, 0.1f, 0.1f, 1f);

    private RectTransform parent;
    private RectTransform self;
    private float parentHeightSize;
    private float selfHeightSize;

    // Prefab du building que ce bouton permet de construire
    public GameObject BuildPrefab { get; private set; }

    // Coût du building (composant BuildCost du prefab), null si le building est gratuit
    public BuildCost Cost { get; private set; }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        parent = (RectTransform)transform.parent;
        self = (RectTransform)transform;

        CalculateSize();
    }

    // Update is called once per frame
    void Update()
    {
        if (parentHeightSize != parent.rect.height)
        {
            CalculateSize();
        }
    }

    /// <summary>
    /// Remplit le bouton avec le building : icône (SpriteRenderer du prefab), nom et action au clic.
    /// </summary>
    public void Setup(GameObject _buildPrefab, Action<BuildButton> _onClick)
    {
        BuildPrefab = _buildPrefab;
        name = $"BuildButton_{_buildPrefab.name}";

        // L'icône est le sprite posé sur le toit du building (enfant "Plus/Plane")
        SpriteRenderer iconRenderer = _buildPrefab.GetComponentInChildren<SpriteRenderer>(true);
        if (icon)
        {
            icon.sprite = iconRenderer ? iconRenderer.sprite : null;
            icon.enabled = icon.sprite != null;
        }

        if (label) label.text = GetDisplayName(_buildPrefab.name);

        // Prix lu depuis le BuildCost du prefab
        Cost = _buildPrefab.GetComponent<BuildCost>();
        EnsureCostLabel();
        if (costLabel) costLabel.text = Cost ? Cost.GetCostText() : "Gratuit";

        GetComponent<Button>().onClick.AddListener(() => _onClick?.Invoke(this));

        SetSelected(false);
    }

    public void SetSelected(bool _selected)
    {
        if (!background) return;

        background.color = _selected
            ? ColorManager.Instance.GetColor("P_Yellow")
            : ColorManager.Instance.GetColor("P_Tan");
    }

    /// <summary>
    /// Affiche le prix en rouge si le joueur n'a pas les ressources nécessaires.
    /// </summary>
    public void RefreshAffordable(IReadOnlyDictionary<ResourcesType, int> _resources)
    {
        if (!costLabel) return;

        bool canAfford = Cost == null || Cost.CanAfford(_resources);
        costLabel.color = canAfford ? AffordableColor : TooExpensiveColor;
    }

    // Crée le texte du prix en haut du bouton (copie du label) si le prefab n'en a pas
    private void EnsureCostLabel()
    {
        if (costLabel || !label) return;

        costLabel = Instantiate(label, label.transform.parent);
        costLabel.name = "Cost (TMP)";

        RectTransform rt = costLabel.rectTransform;
        rt.anchorMin = new Vector2(0.05f, 0.76f);
        rt.anchorMax = new Vector2(0.95f, 0.98f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // On réduit l'icône pour laisser la place au prix
        if (icon)
        {
            RectTransform iconRt = icon.rectTransform;
            iconRt.anchorMax = new Vector2(iconRt.anchorMax.x, Mathf.Min(iconRt.anchorMax.y, 0.76f));
        }
    }

    // "C_Shop" -> "Shop" : le préfixe sert uniquement à trier les builds
    public static string GetDisplayName(string _prefabName)
    {
        int index = _prefabName.IndexOf('_');
        return index >= 0 ? _prefabName.Substring(index + 1) : _prefabName;
    }

    private void CalculateSize()
    {
        parentHeightSize = parent.rect.height;

        selfHeightSize = parentHeightSize * 0.98f;
        self.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, selfHeightSize);
        self.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, selfHeightSize);
    }
}
