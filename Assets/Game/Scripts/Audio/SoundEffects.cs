using UnityEngine;

namespace Audio
{
    public class SoundEffects : MonoBehaviour
    {
        private const float MinPitchVariation = 0.95f;
        private const float MaxPitchVariation = 1.05f;
        private const float MinVolumeVariation = 0.9f;
        private const float MaxVolumeVariation = 1f;

        [SerializeField] private AudioSource _hitSound;
        [SerializeField] private AudioSource _winSound;
        [SerializeField] private AudioSource _collectSound;
        [SerializeField] private AudioSource _uiSound;
        [SerializeField] private AudioSource _footstepSound;
        [SerializeField] private AudioSource _unloadSound;

        public void PlayWinSound()
        {
            PlayRandomized(_winSound);
        }

        public void PlayCollectSound()
        {
            PlayRandomized(_collectSound);
        }

        public void PlayUnloadSound()
        {
            if (_unloadSound != null && !_unloadSound.isPlaying)
            {
                _unloadSound.Play();
            }
        }

        public void PlayUiSound(AudioClip clip)
        {
            if (_uiSound != null && clip != null)
            {
                _uiSound.PlayOneShot(clip);
            }
        }

        public void PlayHitSound(AudioClip clip)
        {
            if (_hitSound == null || clip == null)
            {
                return;
            }

            _hitSound.pitch = Random.Range(MinPitchVariation, MaxPitchVariation);
            _hitSound.volume = Random.Range(MinVolumeVariation, MaxVolumeVariation);
            _hitSound.PlayOneShot(clip);
        }

        public void PlayFootstepSound(AudioClip clip, float volume, float pitch)
        {
            if (_footstepSound == null || clip == null)
            {
                return;
            }

            _footstepSound.pitch = pitch;
            _footstepSound.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public void StopFootstepSound()
        {
            if (_footstepSound != null)
            {
                _footstepSound.Stop();
            }
        }

        private void PlayRandomized(AudioSource source)
        {
            if (source == null)
            {
                return;
            }

            source.pitch = Random.Range(MinPitchVariation, MaxPitchVariation);
            source.volume = Random.Range(MinVolumeVariation, MaxVolumeVariation);
            source.Play();
        }
    }
}
