using UnityEngine;

public class VillageRT : MonoBehaviour
{
    private RectTransform parent;
    private RectTransform self;
    private float parentSize;
    private float selfHeightSize;

    private void Awake()
    {

    }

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
        if (parentSize != parent.rect.height && parentSize != parent.rect.width)
        {
            CalculateSize();
        }
    }

    private void CalculateSize()
    {
        parentSize = (parent.rect.height < parent.rect.width) ? parent.rect.height : parent.rect.width;

        selfHeightSize = parentSize * 0.9f;
        self.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, selfHeightSize);
        self.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, selfHeightSize);
    }
}