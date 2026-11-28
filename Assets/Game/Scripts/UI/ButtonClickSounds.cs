using GameManagers;
using UnityEngine;

namespace UI
{
    public sealed class ButtonClickSounds : MonoBehaviour
    {
        [SerializeField] private AudioClip _clip;
        [SerializeField] private UnityEngine.UI.Button[] _buttons = System.Array.Empty<UnityEngine.UI.Button>();

        private void OnEnable()
        {
            foreach (var button in _buttons)
            {
                if (button != null)
                {
                    button.onClick.AddListener(PlayClick);
                }
            }
        }

        private void OnDisable()
        {
            foreach (var button in _buttons)
            {
                if (button != null)
                {
                    button.onClick.RemoveListener(PlayClick);
                }
            }
        }

        private void PlayClick()
        {
            var soundManager = SoundManager.Instance;
            if (soundManager != null)
            {
                soundManager.PlayUiSound(_clip);
            }
        }
    }
}
