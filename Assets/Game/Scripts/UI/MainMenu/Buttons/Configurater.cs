using UnityEngine;
using YG;

namespace UI.MainMenu.Buttons
{
    [RequireComponent(typeof(SmoothCanvas))]
    public class Configurater : MonoBehaviour
    {
        private void OnEnable()
        {
            if (gameObject.scene.buildIndex > 0)
            {
                YG2.SetModalPause(this, true);
            }
        }

        private void OnDisable() => YG2.SetModalPause(this, false);
    }
}