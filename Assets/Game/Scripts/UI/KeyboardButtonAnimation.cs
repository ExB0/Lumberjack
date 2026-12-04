using DG.Tweening;
using UnityEngine;

namespace UI
{
    internal sealed class KeyboardButtonAnimation
    {
        public KeyboardDemoButton Button { get; set; }

        public Vector2 StartPosition { get; set; }

        public Tween InputTween { get; set; }

        public bool WasPressed { get; set; }
    }
}