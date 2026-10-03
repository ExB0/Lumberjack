using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ArrowLine : MonoBehaviour
{
    [SerializeField] private Transform _to;
    [SerializeField] private float scrollSpeed = 2f;

    private LineRenderer line;
    private Material mat;
    private float uvOffset;
    private Vector3 _offsetY;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.textureMode = LineTextureMode.Tile;
        line.textureScale = new Vector2(1f, 1f);
        mat = line.material;

        _offsetY = _to.position;
        _offsetY.y = 1f;
    }

    void Update()
    {
        line.positionCount = 2;
        line.SetPosition(0, transform.position);

        line.SetPosition(1, _offsetY);

        uvOffset += scrollSpeed * Time.deltaTime;
        mat.mainTextureOffset = new Vector2(-uvOffset, 0f);
    }
}