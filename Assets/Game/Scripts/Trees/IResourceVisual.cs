using System;

namespace Trees
{
    public interface IResourceVisual
    {
        public void PlayHit();

        public void PlayDestroy(Action onComplete);
    }
}