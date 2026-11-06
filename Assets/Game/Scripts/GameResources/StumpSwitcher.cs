using UnityEngine;

public class StumpSwitcher : MonoBehaviour
{
    [Tooltip("Перетащите сюда упавший пенек SM_Generic_Tree_01_Stump (1)")]
    [SerializeField] private GameObject _fallenStump;

    private MeshRenderer _fallenStumpRenderer;

    private void Awake()
    {
        // ВОТ ЗДЕСЬ БЫЛА ОШИБКА: _fallenStump мог быть null.
        if (_fallenStump != null && _fallenStump.TryGetComponent(out MeshRenderer meshRenderer))
        {
            _fallenStumpRenderer = meshRenderer;
        }
        else
        {
            Debug.LogError($"На объекте {gameObject.name} не назначен _fallenStump! Проверьте префаб.", this);
        }
    }

    private void OnEnable()
    {
        if (_fallenStumpRenderer != null)
        {
            _fallenStumpRenderer.enabled = false;
        }
    }

    private void OnDisable()
    {
        if (_fallenStumpRenderer != null)
        {
            _fallenStumpRenderer.enabled = true;
        }
    }
}