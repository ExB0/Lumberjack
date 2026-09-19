using UnityEngine;

namespace UI
{
    public class LevelSelectionController : MonoBehaviour
    {
        private void OnEnable()
        {
            foreach (LevelButtonView button in
                     GetComponentsInChildren<LevelButtonView>(true))
            {
                button.Refresh();
            }
        }
    }
}