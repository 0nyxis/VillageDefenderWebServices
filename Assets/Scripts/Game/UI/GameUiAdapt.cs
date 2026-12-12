using UnityEngine;

public class GameUiAdapt : MonoBehaviour
{
    [SerializeField] private CanvasGroup leaderboard, game;

    private RectTransform ldRect, gameRect;
    private int lastWidth, lastHeight;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Screen.autorotateToPortrait = true;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;

        lastWidth = Screen.width;
        lastHeight = Screen.height;

        AdaptLayout();
    }

    // Update is called once per frame
    void Update()
    {
        if (Screen.width > Screen.height == lastWidth > lastHeight)
            return;

        lastWidth = Screen.width;
        lastHeight = Screen.height;

        AdaptLayout();
    }

    private void AdaptLayout()
    {
        if (!leaderboard || !game)
        {
            Debug.LogWarning("Missing the 2 groups of the Game 'CanvasGroup'.");
            return;
        }

        if (!ldRect || !gameRect)
        {
            ldRect = (RectTransform)leaderboard.transform;
            gameRect = (RectTransform)game.transform;
        }

        if (lastWidth > lastHeight) // Alors c'est Paysage
        {
            // Franchement rien ne change du layout actuelle
            // Mais juste au cas où :
            ldRect.anchorMin = new Vector2(0f, 0f); // Remplace correctement les anchors en Min
            ldRect.anchorMax = new Vector2(0.25f, 1f); // Remplace correctement les anchors en Max
            gameRect.anchorMin = new Vector2(0.25f, 0f); // Remplace correctement les anchors en Min
            gameRect.anchorMax = new Vector2(1f, 1f); // Remplace correctement les anchors en Max


        }
        else if (lastWidth < lastHeight) // Alors c'est Portrait
        {
            ldRect.anchorMin = new Vector2(0f, 0f); // Remplace correctement les anchors en Min
            ldRect.anchorMax = new Vector2(1f, 1f); // Remplace correctement les anchors en Max
            gameRect.anchorMin = new Vector2(0f, 0f); // Remplace correctement les anchors en Min
            gameRect.anchorMax = new Vector2(1f, 1f); // Remplace correctement les anchors en Max


        }
        else
        {
            // Squared Screen ? ;-; why ?
        }

        ldRect.offsetMin = Vector2.zero;
        ldRect.offsetMax = Vector2.zero;
        gameRect.offsetMin = Vector2.zero;
        gameRect.offsetMax = Vector2.zero;
    }
}
