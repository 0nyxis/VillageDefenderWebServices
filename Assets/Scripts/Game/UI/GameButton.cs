using UnityEngine;
using UnityEngine.EventSystems;

public class gameButton : MonoBehaviour, IPointerClickHandler
{
    public void OnPointerClick(PointerEventData pointerEventData)
    {
        GameManager.Instance.LoadGame();
    }
}