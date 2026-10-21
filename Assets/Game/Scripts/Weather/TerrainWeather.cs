using UnityEngine;

public class TerrainWeather : MonoBehaviour
{
    private ParticleSystem[] _particleSystems;

    public ParticleSystem[] ParticleSystems
    {
        get
        {
            _particleSystems = GetComponentsInChildren<ParticleSystem>(true);

            return _particleSystems;
        }
    }
}