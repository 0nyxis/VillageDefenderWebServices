using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Apparence des bâtiments et du sol, générée en pixel art 32×32 par code
/// (aucun asset requis, dans l'esprit de votre UI « tout en code »).
///
/// Pour utiliser vos propres dessins : placez un sprite dans
/// Assets/Resources/Buildings/{id}.png (ex. Buildings/palissade.png) — il remplacera le dessin généré.
/// </summary>
public static class BuildingArt
{
    const int S = 32; // taille d'un sprite = 1 case du village

    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // ── Palette ─────────────────────────────────────────────────────────────
    static readonly Color Wood = new Color(0.56f, 0.37f, 0.20f);
    static readonly Color WoodDark = new Color(0.36f, 0.22f, 0.12f);
    static readonly Color WoodLight = new Color(0.76f, 0.56f, 0.32f);
    static readonly Color Stone = new Color(0.60f, 0.57f, 0.52f);
    static readonly Color StoneDark = new Color(0.40f, 0.38f, 0.35f);
    static readonly Color Metal = new Color(0.55f, 0.60f, 0.63f);
    static readonly Color MetalDark = new Color(0.30f, 0.33f, 0.36f);
    static readonly Color Water = new Color(0.24f, 0.58f, 0.74f);
    static readonly Color WaterLight = new Color(0.56f, 0.84f, 0.92f);
    static readonly Color Pit = new Color(0.16f, 0.11f, 0.07f);
    static readonly Color Roof = new Color(0.61f, 0.10f, 0.04f);
    static readonly Color Rope = new Color(0.80f, 0.70f, 0.48f);
    static readonly Color Clear = new Color(0f, 0f, 0f, 0f);
    static readonly Color32 Outline = new Color32(28, 20, 12, 255);

    /// <summary>Couleur de référence d'une ressource (icônes de l'UI).</summary>
    public static Color ResourceColor(int index)
    {
        switch ((ResourceType)index)
        {
            case ResourceType.Wood: return WoodLight;
            case ResourceType.Scrap: return Metal;
            case ResourceType.Stone: return new Color(0.78f, 0.75f, 0.68f);
            default: return Water;
        }
    }

    // ── Accès ───────────────────────────────────────────────────────────────

    public static Sprite Get(string buildingId)
    {
        Sprite s;
        if (cache.TryGetValue(buildingId, out s)) return s;

        s = Resources.Load<Sprite>("Buildings/" + buildingId);
        if (s == null)
        {
            var c = new PixelCanvas(S);
            Draw(buildingId, c);
            c.AddOutline(Outline);
            s = c.ToSprite(S);
        }
        cache[buildingId] = s;
        return s;
    }

    /// <summary>Case de terre battue (2 variantes pour casser la répétition).</summary>
    public static Sprite Tile(int variant)
    {
        string key = "_tile" + variant;
        Sprite s;
        if (cache.TryGetValue(key, out s)) return s;

        var c = new PixelCanvas(S);
        var rng = new System.Random(variant * 97 + 3);
        Color baseCol = variant == 0 ? new Color(0.42f, 0.33f, 0.22f) : new Color(0.45f, 0.35f, 0.23f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float n = (float)rng.NextDouble() * 0.06f - 0.03f;
                c.Set(x, y, new Color(baseCol.r + n, baseCol.g + n, baseCol.b + n));
            }
        // Quelques cailloux
        for (int i = 0; i < 6; i++)
            c.Rect(rng.Next(2, S - 3), rng.Next(2, S - 3), 2, 1, new Color(baseCol.r - 0.08f, baseCol.g - 0.08f, baseCol.b - 0.06f));
        // Bord sombre pour dessiner la grille
        c.Rect(0, 0, S, 1, new Color(0.25f, 0.19f, 0.12f));
        c.Rect(0, 0, 1, S, new Color(0.25f, 0.19f, 0.12f));

        s = c.ToSprite(S);
        cache[key] = s;
        return s;
    }

    /// <summary>Cadre de sélection (contour de 2 px), teinté via SpriteRenderer.color.</summary>
    public static Sprite Frame()
    {
        Sprite s;
        if (cache.TryGetValue("_frame", out s)) return s;
        var c = new PixelCanvas(S);
        c.Rect(0, 0, S, 2, Color.white);
        c.Rect(0, S - 2, S, 2, Color.white);
        c.Rect(0, 0, 2, S, Color.white);
        c.Rect(S - 2, 0, 2, S, Color.white);
        s = c.ToSprite(S);
        cache["_frame"] = s;
        return s;
    }

    /// <summary>Carré blanc plein, teinté via SpriteRenderer.color.</summary>
    public static Sprite Square()
    {
        Sprite s;
        if (cache.TryGetValue("_square", out s)) return s;
        var c = new PixelCanvas(4);
        c.Rect(0, 0, 4, 4, Color.white);
        s = c.ToSprite(4);
        cache["_square"] = s;
        return s;
    }

    // ── Dessins ─────────────────────────────────────────────────────────────

    static void Draw(string id, PixelCanvas c)
    {
        switch (id)
        {
            case "porte":
                c.Circle(16, 24, 12, StoneDark);
                c.Rect(4, 2, 25, 22, StoneDark);
                c.Circle(16, 24, 10, Stone);
                c.Rect(6, 2, 21, 22, Stone);
                c.Circle(16, 21, 8, Wood);
                c.Rect(8, 2, 17, 19, Wood);
                c.Rect(16, 2, 1, 27, WoodDark);
                c.Rect(8, 8, 17, 2, MetalDark);
                c.Rect(8, 16, 17, 2, MetalDark);
                c.Rect(13, 11, 2, 2, Metal);
                c.Rect(18, 11, 2, 2, Metal);
                break;

            case "palissade":
                for (int i = 0; i < 6; i++)
                {
                    int x = 2 + i * 5;
                    c.Rect(x, 4, 4, 20, i % 2 == 0 ? Wood : WoodLight);
                    c.Rect(x, 24, 4, 2, i % 2 == 0 ? Wood : WoodLight);
                    c.Rect(x + 1, 26, 2, 2, i % 2 == 0 ? Wood : WoodLight);
                }
                c.Rect(1, 9, 30, 2, WoodDark);
                c.Rect(1, 18, 30, 2, WoodDark);
                break;

            case "barbeles":
                c.Rect(3, 3, 3, 24, WoodDark);
                c.Rect(26, 3, 3, 24, WoodDark);
                c.Line(5, 7, 27, 23, MetalDark, 1);
                c.Line(5, 23, 27, 7, MetalDark, 1);
                c.Line(5, 15, 27, 15, Metal, 1);
                for (int x = 8; x < 26; x += 4)
                {
                    c.Set(x, 16, Metal); c.Set(x, 14, Metal);
                    c.Set(x - 1, 15, MetalDark); c.Set(x + 1, 15, MetalDark);
                }
                break;

            case "pieux":
                c.Rect(2, 3, 28, 20, new Color(0.33f, 0.24f, 0.15f));
                c.Rect(4, 5, 24, 16, Pit);
                for (int i = 0; i < 5; i++)
                {
                    int x = 6 + i * 5;
                    c.Line(x, 6, x + 2, 24, Wood, 2);
                    c.Set(x + 2, 25, WoodLight); c.Set(x + 3, 26, WoodLight);
                }
                break;

            case "mur":
                c.Rect(2, 3, 28, 22, StoneDark);
                for (int row = 0; row < 4; row++)
                {
                    int y = 4 + row * 5;
                    int offset = row % 2 == 0 ? 0 : 4;
                    for (int bx = 3 - offset; bx < 29; bx += 8)
                    {
                        int x0 = Mathf.Max(bx, 3);
                        int x1 = Mathf.Min(bx + 7, 29);
                        if (x1 > x0) c.Rect(x0, y, x1 - x0, 4, (row + bx) % 3 == 0 ? new Color(0.66f, 0.63f, 0.57f) : Stone);
                    }
                }
                c.Rect(2, 25, 7, 4, Stone);
                c.Rect(12, 25, 8, 4, Stone);
                c.Rect(23, 25, 7, 4, Stone);
                break;

            case "tourelle":
                c.Rect(9, 20, 14, 10, MetalDark);
                c.Rect(10, 21, 12, 8, Water);
                c.Rect(12, 26, 4, 1, WaterLight);
                c.Circle(15, 11, 10, StoneDark);
                c.Circle(15, 11, 8, Stone);
                c.Circle(15, 12, 6, Metal);
                c.Rect(15, 11, 13, 4, MetalDark);
                c.Rect(13, 13, 3, 2, WaterLight);
                c.Set(30, 14, Water); c.Set(30, 11, Water); c.Set(31, 12, WaterLight);
                break;

            case "tour":
                c.Line(8, 1, 11, 19, WoodDark, 2);
                c.Line(24, 1, 21, 19, WoodDark, 2);
                c.Line(9, 5, 22, 14, Wood, 1);
                c.Line(23, 5, 10, 14, Wood, 1);
                c.Rect(6, 18, 21, 4, Wood);
                c.Rect(8, 22, 17, 5, WoodDark);
                c.Rect(12, 23, 9, 3, Pit);
                for (int k = 0; k < 5; k++) c.Rect(6 + k * 2, 27 + k, 21 - k * 4, 1, Roof);
                break;

            case "puits":
                c.Rect(4, 9, 2, 20, WoodDark);
                c.Rect(26, 9, 2, 20, WoodDark);
                c.Rect(4, 26, 24, 2, Wood);
                c.Circle(16, 11, 10, StoneDark);
                c.Circle(16, 11, 8, Stone);
                c.Circle(16, 11, 5, Water);
                c.Rect(13, 13, 3, 1, WaterLight);
                c.Rect(16, 16, 1, 10, Rope);
                c.Rect(14, 14, 5, 3, WoodDark);
                break;

            case "scierie":
                DrawLog(c, 8, 7);
                DrawLog(c, 19, 7);
                DrawLog(c, 13, 16);
                c.Circle(24, 24, 7, MetalDark);
                c.Circle(24, 24, 6, Metal);
                c.Circle(24, 24, 2, MetalDark);
                for (int a = 0; a < 8; a++)
                {
                    float ang = a * Mathf.PI / 4f;
                    c.Rect(24 + Mathf.RoundToInt(Mathf.Cos(ang) * 7f), 24 + Mathf.RoundToInt(Mathf.Sin(ang) * 7f), 2, 2, MetalDark);
                }
                break;

            case "atelier":
                for (int a = 0; a < 8; a++)
                {
                    float ang = a * Mathf.PI / 4f;
                    c.Rect(15 + Mathf.RoundToInt(Mathf.Cos(ang) * 10f), 13 + Mathf.RoundToInt(Mathf.Sin(ang) * 10f), 4, 4, MetalDark);
                }
                c.Circle(16, 14, 10, MetalDark);
                c.Circle(16, 14, 9, Metal);
                c.Circle(16, 14, 4, MetalDark);
                c.Circle(16, 14, 2, Clear);
                c.Line(2, 30, 9, 23, WoodDark, 2);
                c.Rect(0, 27, 6, 5, MetalDark);
                break;

            case "abri":
                c.Rect(3, 3, 26, 26, StoneDark);
                c.Rect(4, 4, 24, 24, Stone);
                c.Rect(8, 8, 16, 16, WoodDark);
                c.Rect(9, 9, 14, 14, Wood);
                c.Rect(9, 13, 14, 1, WoodDark);
                c.Rect(9, 18, 14, 1, WoodDark);
                c.Rect(14, 15, 4, 2, Metal);
                c.Rect(4, 4, 2, 2, StoneDark);
                c.Rect(26, 26, 2, 2, StoneDark);
                break;

            default:
                c.Rect(6, 6, 20, 20, Roof);
                break;
        }
    }

    static void DrawLog(PixelCanvas c, int x, int y)
    {
        c.Circle(x, y, 5, WoodDark);
        c.Circle(x, y, 4, WoodLight);
        c.Circle(x, y, 2, Wood);
        c.Set(x, y, WoodDark);
    }

    // ── Mini-toile de pixels ────────────────────────────────────────────────

    class PixelCanvas
    {
        readonly int size;
        readonly Color[] px;

        public PixelCanvas(int size)
        {
            this.size = size;
            px = new Color[size * size]; // transparent par défaut
        }

        public void Set(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            px[y * size + x] = c;
        }

        public void Rect(int x, int y, int w, int h, Color c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) Set(i, j, c);
        }

        public void Circle(int cx, int cy, int r, Color c)
        {
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                    if (i * i + j * j <= r * r + r) Set(cx + i, cy + j, c);
        }

        public void Line(int x0, int y0, int x1, int y1, Color c, int thickness)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int s = 0; s <= steps; s++)
            {
                float t = steps == 0 ? 0f : s / (float)steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                Rect(x, y, thickness, thickness, c);
            }
        }

        /// <summary>Contour sombre d'1 px autour de la forme, pour l'effet pixel art.</summary>
        public void AddOutline(Color32 color)
        {
            var copy = (Color[])px.Clone();
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    if (copy[y * size + x].a > 0.1f) continue;
                    if (Opaque(copy, x + 1, y) || Opaque(copy, x - 1, y) || Opaque(copy, x, y + 1) || Opaque(copy, x, y - 1))
                        px[y * size + x] = color;
                }
        }

        bool Opaque(Color[] data, int x, int y)
        {
            if (x < 0 || y < 0 || x >= size || y >= size) return false;
            return data[y * size + x].a > 0.1f;
        }

        public Sprite ToSprite(float pixelsPerUnit)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }
    }
}
