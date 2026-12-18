using UnityEngine;
using UnityEngine.EventSystems;

public class GameButton : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData pointerEventData)
    {
        // On ne lance le jeu qu'une fois connecté (voir MenuScript)
        if (StatsManager.Instance == null || !StatsManager.Instance.IsLoggedIn)
        {
            if (!StatsManager.Instance.IsLoggedIn) Debug.Log("aaaa");
            Debug.LogWarning("Connectez-vous avant de lancer le village.");
            return;
        }

        // [HTTP] Le village est chargé au début de la scène Game (TROU 1 dans GameScript.Start
        // et StatsManager.LoadGameStats()). Rien à appeler ici.
        GameManager.Instance.LoadScene("Game");
    }
}
