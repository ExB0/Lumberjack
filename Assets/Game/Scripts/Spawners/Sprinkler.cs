using UnityEngine;

namespace Spawners
{
    public class Sprinkler : ComponentPool<ParticleSystem>
    {
        protected override void OnCreated(ParticleSystem instance)
        {
            var main = instance.main;
            main.playOnAwake = false;
            main.stopAction = ParticleSystemStopAction.None;
        }

        protected override void OnRelease(ParticleSystem instance)
        {
            base.OnRelease(instance);

            if (instance != null)
            {
                instance.transform.localScale = Vector3.one;
            }
        }
    }
}