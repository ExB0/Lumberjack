using GameManagers;
using UnityEngine;

namespace UI.MainMenu
{
    public sealed class MainMenuButtonSound : MonoBehaviour
    {
        [SerializeField] private AudioClip _clip;

        public void Play()
        {
            var soundManager = SoundManager.Instance;
            if (soundManager != null)
                soundManager.PlayHitSound(_clip);
        }
    }
}
