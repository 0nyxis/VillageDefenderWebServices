using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

public class UiManager : MonoBehaviour
{
    //////////////////////////////////////////////////////////////////////////////////////
    static readonly Color P_DarkGreen = new Color(0.122f, 0.141f, 0.039f, 1f);
    static readonly Color P_Green = new Color(0.224f, 0.341f, 0.110f, 1f);
    static readonly Color P_Brown = new Color(0.447f, 0.255f, 0.075f, 1f);
    static readonly Color P_Dim = new Color(0f, 0f, 0f, 0.55f);

    //////////////////////////////////////////////////////////////////////////////////////

    private GameManager gm;
    private GameObject menuPanel, hudPanel, gameOverPanel, settingsPanel; // HUD pour le game
    private RectTransform canvasRt;
    private RectTransform hudRt;
    private Rect lastSafe; // Screen Safe Area
    private Sprite round;
    private Font font;


    Text hudText01, hudText02, hudText03, hudText04, hudText05;

    //////////////////////////////////////////////////////////////////////////////////////

    public void Build(GameManager _gm)
    {
        gm = _gm;
        font = GetFont();
        round = MakeRoundedSprite();

        BuildHud();
    }

    private void BuildHud()
    {
        var p = Panel("HUD", canvasRt, Color.clear);
        hudPanel = p.gameObject;
        hudRt = p;
        ApplySafeArea(hudRt);
        lastSafe = Screen.safeArea;

#if UNITY_STANDALONE_WIN
        hudText01 = MakeText(p, "0", 150, Color.white, A(0.5f, 0.84f), Vector2.zero, new Vector2(800f, 190f));
        AddShadow(hudText01);

        hudText02 = MakeText(p, "ÉTAGE 0", 42, Color.white, A(0.5f, 0.70f), Vector2.zero, new Vector2(700f, 70f));
        AddShadow(hudText02);

        hudText03 = MakeText(p, "RECORD 0", 28, Color.white, A(0f, 1f), new Vector2(30f, -30f), new Vector2(350f, 55f), FontStyle.Bold, TextAnchor.MiddleLeft);
        AddShadow(hudText03);

        hudText04 = MakeText(p, "CLIQUEZ POUR POSER LE BLOC", 30, Color.white, A(0.5f, 0.10f), Vector2.zero, new Vector2(900f, 60f));
        AddShadow(hudText04);

        hudText05 = MakeText(p, "", 66, P_Brown, A(0.5f, 0.56f), Vector2.zero, new Vector2(800f, 190f));
        AddShadow(hudText05);
        hudText05.gameObject.SetActive(false);

        MakeButton(p, "II", A(1f, 1f), new Vector2(-55f, -35f), new Vector2(75f, 75f), new Color(1f, 1f, 1f, 0.8f), P_DarkGreen, () => gm.Settings(), 34);
#else
        var touch = p.gameObject.AddComponent<EnhancedTouchSupport>();
        touch.EnableEnhancedTouchSupport();
#endif
    }

    /// <summary>
    /// Visuel petit et rapide pour créer des Vector2 à base de 2 Floats
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <returns></returns>
    static Vector2 A(float x, float y) { return new Vector2(x, y); }

    /// <summary>
    /// Defini la Safe Area, là où le UI pourra être placé
    /// </summary>
    /// <param name="rt"></param>
    void ApplySafeArea(RectTransform rt)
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
    /// Permet de return un RectTransform
    /// </summary>
    /// <param name="name"></param>
    /// <param name="parent"></param>
    /// <returns></returns>
    private RectTransform NewRectTransform(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    /// <summary>
    /// Stretch au maximum le rectTransform envoyé
    /// </summary>
    /// <param name="rt"></param>
    private void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Set le panel de la bonne manière
    /// </summary>
    /// <param name="name"></param>
    /// <param name="parent"></param>
    /// <param name="bg"></param>
    /// <returns></returns>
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
    /// Permet de créer le texte au complet
    /// </summary>
    /// <param name="parent"></param>
    /// <param name="content"></param>
    /// <param name="size"></param>
    /// <param name="color"></param>
    /// <param name="anchor"></param>
    /// <param name="pos"></param>
    /// <param name="box"></param>
    /// <param name="style"></param>
    /// <param name="align"></param>
    /// <returns></returns>
    Text MakeText(Transform parent, string content, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box, FontStyle style = FontStyle.Bold, TextAnchor align = TextAnchor.MiddleCenter)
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

    Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color textColor, UnityAction onClick, int fontSize)
    {
        var rt = NewRectTransform(label + "Button", parent);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = round;
        img.type = Image.Type.Sliced;
        img.color = bg;

        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors;
        colors.highlightedColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        b.colors = colors;
        // b.onClick.AddListener(() => {AudioManager.Instance.PlayClick(); onClick();});

        MakeText(rt, label, fontSize, textColor, A(0.5f, 0.5f), Vector2.zero, size);
        return b;
    }

    /// <summary>
    /// Vient ajouter des ombres aux textes, juste avec le component Shadow ;-;
    /// </summary>
    /// <param name="t"></param>
    void AddShadow(Text t)
    {
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.25f);
        s.effectDistance = new Vector2(4f, -4f);
    }

    /// <summary>
    /// Set à charger la font correctement
    /// </summary>
    /// <returns></returns>
    private static Font GetFont()
    {
#if UNITY_2022_2_OR_NEWER
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
    }

    /// <summary>
    /// Fonction trouvé sur internet pour faire des beaux sprites rond adaptatifs ;-; personne n'est parfait hein ;-;
    /// </summary>
    /// <returns></returns>
    static Sprite MakeRoundedSprite()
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
}
