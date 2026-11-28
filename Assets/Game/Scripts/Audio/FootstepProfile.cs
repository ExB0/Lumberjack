using UnityEngine;

namespace Audio
{
    [CreateAssetMenu(menuName = "Audio/Footstep Profile")]
    public sealed class FootstepProfile : ScriptableObject
    {
        [SerializeField] private AudioClip[] _clips = System.Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] private float _volume = 0.65f;
        [SerializeField] private Vector2 _pitchRange = new Vector2(0.96f, 1.04f);

        public float Volume => _volume;
        public float RandomPitch => Random.Range(_pitchRange.x, _pitchRange.y);

        public AudioClip ChooseClip(ref int previousIndex)
        {
            if (_clips.Length == 0)
            {
                return null;
            }

            int index = Random.Range(0, _clips.Length);
            if (_clips.Length > 1 && previousIndex >= 0 && previousIndex < _clips.Length)
            {
                index = (previousIndex + Random.Range(1, _clips.Length)) % _clips.Length;
            }

            previousIndex = index;
            return _clips[index];
        }
    }
}
