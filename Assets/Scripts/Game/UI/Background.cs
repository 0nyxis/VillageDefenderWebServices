using UnityEngine;
using UnityEngine.UI;

public class Background : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        GetComponent<RawImage>().color = ColorManager.Instance.GetColor("P_LightDimBrown");
    }
}
