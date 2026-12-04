using System.Collections.Generic;
using UnityEngine;

namespace Utils
{
    public class ClearChildrenOnEnable : MonoBehaviour
    {
        [SerializeField] private ActionType _actionOnEnable = ActionType.Destroy;
        [SerializeField] private List<Transform> _childrenToKeep = new List<Transform>();

        public enum ActionType
        {
            Destroy,
            Deactivate,
            Detach,
        }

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