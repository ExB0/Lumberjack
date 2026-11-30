using UnityEngine;

namespace Animations
{
    internal static class AppearParticles
    {
        private const float EmissionPerUnitWidth = 10f;
        private const float FallbackWidth = 4f;

        public static void Play(ParticleSystem prefab, Transform parent, GameObject building)
        {
            if (prefab == null)
            {
                return;
            }

            ParticleSystem root = Object.Instantiate(prefab, parent.position, Quaternion.identity, parent);
            float width = GetWidth(building);

            foreach (ParticleSystem particles in root.GetComponentsInChildren<ParticleSystem>())
            {
                var shape = particles.shape;
                shape.radius = width;
                var emission = particles.emission;
                emission.rateOverTime = width * EmissionPerUnitWidth;
                particles.Play();
            }
        }

        private static float GetWidth(GameObject building)
        {
            if (building == null)
            {
                return FallbackWidth;
            }

            Renderer[] renderers = building.GetComponentsInChildren<Renderer>();

            if (renderers.Length == 0)
            {
                return FallbackWidth;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return Mathf.Max(bounds.size.x, bounds.size.z);
        }
    }
}