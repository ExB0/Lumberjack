using UnityEngine;

namespace GameAudio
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

        public void PlayWinSound()
        {
            PlayRandomized(_winSound);
        }

        public void PlayCollectSound()
        {
            PlayRandomized(_collectSound);
        }

        public void PlayHitSound(AudioClip clip)
        {
            if (_hitSound == null || clip == null)
                return;

            _hitSound.pitch = Random.Range(MinPitchVariation, MaxPitchVariation);
            _hitSound.volume = Random.Range(MinVolumeVariation, MaxVolumeVariation);
            _hitSound.PlayOneShot(clip);
        }

        private void PlayRandomized(AudioSource source)
        {
            if (source == null)
                return;

            source.pitch = Random.Range(MinPitchVariation, MaxPitchVariation);
            source.volume = Random.Range(MinVolumeVariation, MaxVolumeVariation);
            source.Play();
        }
    }
}