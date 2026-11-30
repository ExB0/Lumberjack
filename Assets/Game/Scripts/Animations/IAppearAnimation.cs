using DG.Tweening;
using UnityEngine;

namespace Animations
{
    internal interface IAppearAnimation
    {
        public void AddTo(Sequence sequence, Transform target);
    }
}