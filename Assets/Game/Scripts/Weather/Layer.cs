using System;
using UnityEngine;

namespace Weather
{
    [Serializable]
    public struct Layer
    {
        [SerializeField] private ParticleSystem _particle;
        [Min(0f)][SerializeField] private float _rate;

        public readonly ParticleSystem Particle => _particle;

        public readonly float Rate => _rate;

        public void SetParticleSystem(ParticleSystem particle)
        {
            if (particle == null)
            {
                Debug.LogWarning("ParticleSystem == null");
            }

            _particle = particle;
        }

        public void SetRate(float rate)
        {
            _rate = rate;
        }

        public readonly void SetPositionParticleSystem(Vector3 position)
        {
            _particle.transform.position = position;
        }
    }
}