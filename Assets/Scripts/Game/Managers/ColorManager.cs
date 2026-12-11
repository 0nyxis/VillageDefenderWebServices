
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ColorManager : MonoBehaviour
{
    public static ColorManager Instance;

    private void Awake()
    {
        // Vérifie si une instance existe déjà
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Définit cette instance comme Singleton
        Instance = this;

        // Conserve le GameManager entre les scènes
        DontDestroyOnLoad(gameObject);
    }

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

    public Color GetColor(string colorName)
    {
        if (palette.TryGetValue(colorName, out Color color))
        {
            return color;
        }

        Debug.LogError("Color not found: " + colorName);
        return Color.white;
    }
}
