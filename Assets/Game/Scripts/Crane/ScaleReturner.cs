using UnityEngine;

namespace Crane
{
    public class ScaleReturner : MonoBehaviour
    {
        [SerializeField] private GameObject _gameObject;

        private Vector3 _initialScale; // Переменная для хранения стартового масштаба

        private void Awake()
        {
            // Проверяем, что объект назначен, и запоминаем его стартовый локальный масштаб
            if (_gameObject != null)
            {
                _initialScale = _gameObject.transform.localScale;
            }
            else
            {
                Debug.LogError("[ScaleReturner] Игровой объект не назначен в инспекторе!", this);
            }
        }

        private void OnDisable()
        {
            // При отключении скрипта или объекта возвращаем масштаб на место
            if (_gameObject != null)
            {
                _gameObject.transform.localScale = _initialScale;
            }
        }
    }
}
