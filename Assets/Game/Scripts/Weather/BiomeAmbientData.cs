using System;
using UnityEngine;

namespace Weather
{

    [RequireComponent(typeof(Collider))]
    public class BiomeAmbientData : MonoBehaviour
    {
        [Header("Настройки биома")]
        public BiomeType type;

        [Tooltip("Высота, на которой будут спавниться частицы над игроком")]
        public float heightOffset = 12f;

        [Header("Слои частиц")]
        public Layer[] layers;

        public Collider ZoneCollider { get; private set; }

        private void Awake()
        {
            ZoneCollider = GetComponent<Collider>();
        }
    }
}