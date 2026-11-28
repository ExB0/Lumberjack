using DG.Tweening;
using UnityEngine;

namespace UI
{
    internal sealed class KeyboardButtonAnimation
    {
        public KeyboardDemoButton Button;
        public Vector2 StartPosition;
        public Tween InputTween;
        public bool WasPressed;
    }
}
