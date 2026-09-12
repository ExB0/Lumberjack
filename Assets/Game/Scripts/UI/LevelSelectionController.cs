using UnityEngine;

namespace UI
{
    public class LevelSelectionScreen : MonoBehaviour
    {
        private void OnEnable()
        {
            var buttons = GetComponentsInChildren<LevelButtonView>(includeInactive: true);
            foreach (var button in buttons)
                button.Refresh();
        }
    }
}