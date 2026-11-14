using Player;
using UnityEngine;

namespace UI
{
    public class BackpackInitializer : MonoBehaviour
    {
        [SerializeField] private BackpackStacks _backpackStacks;

        private ResourceCounterUI[] _resourceCounters;

        private void Awake()
        {
           
        }

        private void Start()
        {
            //_resourceCounters = GetComponentsInChildren<ResourceCounterUI>();

            //if (_resourceCounters.Length > 0)
            //{
            //    Debug.LogWarning($"ResourceCounterUI.Length > 0");
            //    return;
            //}

            //foreach (ResourceCounterUI resourceCounter in _resourceCounters)
            //{
            //    resourceCounter.SetBackpackStacks(_backpackStacks);
            //}
        }
    }
}