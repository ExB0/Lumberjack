using System;

namespace GameResources
{
    public interface IResourceVisual
    {
        public void PlayHit();

        public void PlayDestroy(Action onComplete);

        public void ResetToStart();
    }
}
