using System;
using UnityEngine;

namespace Tutorial.Tutorial3D
{
    [Serializable]
    public class TutorialStep
    {
        [SerializeField] private Transform _target;

        [Min(0f)] public float completionDistance = 1f;

        public Transform Target => _target;
    }
}
