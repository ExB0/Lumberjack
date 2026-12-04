using Audio;
using UnityEngine;

namespace Spawners
{
    public class AudioPool : ComponentPool<Voiceover>
    {
        public Voiceover PlayAt(Vector3 position)
        {
            Voiceover instance = Get();

            instance.transform.position = position;

            instance.Play();

            return instance;
        }
    }
}