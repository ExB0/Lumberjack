using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    public class TraderRequirementView : MonoBehaviour
    {
        public void Bind(List<UnloadingArea.TraderRequirement> requirements) { }
        public void OnItemTraded(int amount, int earned, float duration) { }
    }
}