using System.Collections.Generic;
using UnityEngine;

namespace UnloadingArea
{
    public class ListNecessarySupplies : MonoBehaviour
    {
        [SerializeField] private List<UnloadRequirement> _requirements = new();

        public List<UnloadRequirement> Requirements => _requirements;

        public int GetRequiredAmount(Loot.LootType type)
        {
            foreach (var req in _requirements)
            {
                if (req != null && req.LootType == type)
                {
                    return req.RequiredAmount;
                }
            }

            return 0;
        }
    }
}