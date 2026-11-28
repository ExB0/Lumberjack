using GameManagers;
using UnityEngine;

namespace Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class AmbienceSource : MonoBehaviour
    {
        private AudioSource _source;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
        }

        private void OnEnable()
        {
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlayAmbience(_source);
            }
        }

        private void OnDisable()
        {
            _source.Stop();
        }
    }
}
