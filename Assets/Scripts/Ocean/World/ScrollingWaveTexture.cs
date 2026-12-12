using UnityEngine;

public class ScrollingWater : MonoBehaviour
{
    public float scrollSpeed = 0.1f;

    private Renderer rend;
    private Material material;

    void Start()
    {
        rend = GetComponent<Renderer>();
        material = rend.material;
    }

    void Update()
    {
        Vector2 offset = material.mainTextureOffset;

        offset.x += scrollSpeed * Time.deltaTime;

        material.mainTextureOffset = offset;
    }
}
