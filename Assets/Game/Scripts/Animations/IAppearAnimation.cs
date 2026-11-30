using DG.Tweening;
using UnityEngine;

namespace Animations
{
    internal interface IAppearAnimation
    {
        void AddTo(Sequence sequence, Transform target);
    }
}