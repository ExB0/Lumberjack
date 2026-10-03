using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ArrowLine : MonoBehaviour
{
    [SerializeField] private Transform _to;

    private LineRenderer line;

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.textureMode = LineTextureMode.Tile;
        
        line.textureScale = new Vector2(3f, 1f);
    }

    private void Update()
    {
        UpdateLine(_to.position);
    }

    public void UpdateLine(Vector3 to)
    {
        line.positionCount = 2;
        line.SetPosition(0, transform.position);
        line.SetPosition(1, to);
    }
}