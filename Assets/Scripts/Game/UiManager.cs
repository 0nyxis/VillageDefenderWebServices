using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System.Collections.Generic;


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

    //////////////////////////////////////////////////////////////////////////////////////

    private GameManager gm;
    private GameObject menuPanel, hudPanel, gameOverPanel, settingsPanel; // HUD pour le game
    private RectTransform canvasRt;
    private RectTransform hudRt;
    private Rect lastSafe; // Screen Safe Area
    private Sprite round;
    private Font font;


    Text hudTitle, hudSubTitle, hudTextSupp;

    //////////////////////////////////////////////////////////////////////////////////////
    //////////////////////////////////////////////////////////////////////////////////////

    void Update()
    {
        if (hudRt != null && Screen.safeArea != lastSafe)
        {
            lastSafe = Screen.safeArea;
            ApplySafeArea(hudRt);
        }
    }

    public void Build(GameManager _gm)
    {
        gm = _gm;
        font = GetFont();
        round = MakeRoundedSprite();

        CreateEventSystem();
        CreateCanvas();

        BuildHud();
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

#if UNITY_STANDALONE_WIN
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
#else
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
#endif

        go.AddComponent<GraphicRaycaster>();
        canvasRt = go.GetComponent<RectTransform>();
    }

    private void BuildHud()
    {
        var p = Panel("HUD", canvasRt, palette["P_SoftGray"]);
        hudPanel = p.gameObject;
        hudRt = p;
        ApplySafeArea(hudRt);
        lastSafe = Screen.safeArea;

#if UNITY_STANDALONE_WIN
        hudTitle = MakeText(p, "HORDES", 150, palette["P_LightBone"], A(0.5f, 0.84f), Vector2.zero, new Vector2(800f, 190f));
        AddShadow(hudTitle);

        hudSubTitle = MakeText(p, "Saurez-vous survivre", 42, palette["P_LightBone"], A(0.5f, 0.75f), Vector2.zero, new Vector2(700f, 70f));
        AddShadow(hudSubTitle);

        hudTextSupp = MakeText(p, "TypeShit", 30, palette["P_LightBone"], A(0.5f, 0.08f), Vector2.zero, new Vector2(900f, 60f));
        AddShadow(hudTextSupp);


        MakeButton(p, "☼", A(1f, 1f), new Vector2(-55f, -55f), new Color(1f, 1f, 1f, 0.8f), palette["P_DarkGreen"], () => gm.Settings(), 34, new Vector2(20f,20f));

        MakeButton(p, "Join your village", A(0.5f, 0.6f), new Vector2(0, 0), new Color(1f, 1f, 1f, 0.8f), palette["P_DarkGreen"], () => gm.Settings(), 40);

        MakeButton(p, "Visit villages", A(0.5f, 0.48f), new Vector2(0, 0), new Color(1f, 1f, 1f, 0.8f), palette["P_DarkGreen"], () => gm.Settings(), 40);

        MakeButton(p, "Quit", A(0.5f, 0.36f), new Vector2(0, 0), new Color(1f, 1f, 1f, 0.8f), palette["P_DarkGreen"], () => gm.Settings(), 40);
#else
        var touch = p.gameObject.AddComponent<EnhancedTouchSupport>();
        touch.EnableEnhancedTouchSupport();

        // Vertion mobile à réaliser plus tard, pour l'instant on se concentre sur le PC
#endif
    }

    //////////////////////////////////////////////////////////////////////////////////////
    //////////////////////////////////////////////////////////////////////////////////////

    #region Helper Functions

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
    /// Créer correctement un bouton placable
    /// </summary>
    /// <param name="parent"></param>
    /// <param name="label"></param>
    /// <param name="anchor"></param>
    /// <param name="pos"></param>
    /// <param name="bg"></param>
    /// <param name="textColor"></param>
    /// <param name="onClick"></param>
    /// <param name="fontSize"></param>
    /// <returns></returns>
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

        // b.onClick.AddListener(() => { AudioManager.Instance.PlayClick(); onClick(); });
        return b;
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
    /// <returns></returns>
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
    /// <param name="rt"></param>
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
    /// <param name="t"></param>
    private void AddShadow(Text t)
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

    #endregion
}
