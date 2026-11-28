
using Movement;
using UnityEngine;
using Carts;

namespace Crane
{
    public class CartCraneManager : MonoBehaviour
    {
        [Header("Ссылки на объекты")]
        [SerializeField] private Cart _cart;
        [SerializeField] private CartManager _cartManager;
        [SerializeField] private CraneController _crane;

        private void OnEnable()
        {
            if (_cart == null || _cartManager == null || _crane == null)
            {
                Debug.LogError(
                    "[CartCraneManager] Не назначены ссылки!",
                    this);

                return;
            }

            _cart.Emptied += OnCartEmptied;
            _cartManager.BecameReady += OnCartReady;
        }

        private void OnDisable()
        {
            if (_cart != null)
            {
                _cart.Emptied -= OnCartEmptied;
            }

            if (_cartManager != null)
            {
                _cartManager.BecameReady -= OnCartReady;
            }
        }

        private void OnCartEmptied()
        {
            _crane.PauseWork();
        }

        private void OnCartReady()
        {
            _crane.ResumeWork();
        }
    }
}
