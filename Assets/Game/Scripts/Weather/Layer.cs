using System;
using UnityEngine;

[Serializable]
public struct Layer
{
    public ParticleSystem particles;
    [Min(0f)] public float rate;
}