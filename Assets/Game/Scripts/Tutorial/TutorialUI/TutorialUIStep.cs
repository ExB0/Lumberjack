using System;
using UnityEngine;
using UnityEngine.UI;

namespace Tutorial.TutorialUI
{
    [Serializable]
    public class TutorialUIStep
    {
        [SerializeField] private RectTransform _target;
        [SerializeField] private Button _button;

        public RectTransform Target =>
            _target;

        public Button Button =>
            _button;
    }
}
