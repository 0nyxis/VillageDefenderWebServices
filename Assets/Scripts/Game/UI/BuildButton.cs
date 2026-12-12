using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class BuildButton : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text label;

    private RectTransform parent;
    private RectTransform self;
    private float parentHeightSize;
    private float selfHeightSize;

    // Prefab du building que ce bouton permet de construire
    public GameObject BuildPrefab { get; private set; }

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
