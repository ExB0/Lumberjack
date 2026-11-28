using System.Collections.Generic;
using UnityEngine;

namespace Utils
{
    public class ClearChildrenOnEnable : MonoBehaviour
    {
        public enum ActionType
        {
            Destroy,    
            Deactivate, 
            Detach      
        }

        [Header("Действие с детьми при включении")]
        [SerializeField] private ActionType _actionOnEnable = ActionType.Destroy;

        [Header("Исключения (кого НЕ трогать)")]
        [Tooltip("Перетащите сюда дочерние объекты, которые должны остаться (например, визуал или коллайдер)")]
        [SerializeField] private List<Transform> _childrenToKeep = new List<Transform>();

        private void OnEnable()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);

                if (_childrenToKeep.Contains(child))
                {
                    continue;
                }

                switch (_actionOnEnable)
                {
                    case ActionType.Destroy:
                        Destroy(child.gameObject);
                        break;

                    case ActionType.Deactivate:
                        child.gameObject.SetActive(false);
                        break;

                    case ActionType.Detach:
                        child.SetParent(null);
                        break;
                }
            }
        }
    }
}