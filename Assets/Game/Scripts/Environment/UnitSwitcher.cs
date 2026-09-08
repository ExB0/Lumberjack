using UnityEngine;

public class UnitSwitcher : MonoBehaviour
{
    [SerializeField] GameObject _unit;

    public void Create(Vector3 position, Transform parent)
    {
        Instantiate(_unit, position, Quaternion.identity, parent);
    }
}