using DG.Tweening;
using UnityEngine;

namespace GameResources
{
    public sealed class ResourceSpawnState
    {
        internal ResourceSpawnState(ResourceRespawnPoint point)
        {
            Point = point;
        }

        public ResourceRespawnPoint Point { get; }

        public Resource Current { get; private set; }

        public GameObject Visual { get; private set; }

        public Tween DelayTween { get; private set; }

        public Tween EmergeTween { get; private set; }

        internal void SetCurrent(Resource resource) => 
            Current = resource;

        internal void SetVisual(GameObject visual) => 
            Visual = visual;

        internal void SetDelayTween(Tween tween) => 
            DelayTween = tween;

        internal void SetEmergeTween(Tween tween) => 
            EmergeTween = tween;
    }
}