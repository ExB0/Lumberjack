using UnityEngine;

public class UnitSwitcher : MonoBehaviour
{
    [SerializeField]
    private GameObject _unit;

    public GameObject Create(Vector3 position, Transform parent)
    {
        return Instantiate(_unit, position, Quaternion.identity, parent);
    }
}