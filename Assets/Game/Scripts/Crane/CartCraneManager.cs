using Movement;
using UnityEngine;

public class CartCraneManager : MonoBehaviour
{
    [Header("Ссылки на объекты")]
    [SerializeField] private Cart _cart;
    [SerializeField] private CraneController _crane;

    private void OnEnable()
    {
        if (_cart != null && _crane != null)
        {
            _cart.OnCartFull += HandleCartFull;
            _cart.OnCartEmpty += HandleCartEmpty;
        }
    }

    private void OnDisable()
    {
        if (_cart != null && _crane != null)
        {
            _cart.OnCartFull -= HandleCartFull;
            _cart.OnCartEmpty -= HandleCartEmpty;
        }
    }

    private void HandleCartFull()
    {
        Debug.Log("[Manager] Тележка заполнена. Кран останавливается.");
        _crane.PauseWork();
    }

    private void HandleCartEmpty()
    {
        Debug.Log("[Manager] Тележка опустела. Кран возобновляет работу.");
        _crane.ResumeWork();
    }
}