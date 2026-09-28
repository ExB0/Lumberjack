using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using YG;

namespace UI.LanguageSelection
{
    public class LanguageSwitcher : MonoBehaviour
    {
        private Dictionary<Toggle, string> _map;

        private void Awake()
        {
            _map = new Dictionary<Toggle, string>();

            FillMap();

            ForEachPair((toggle, _) =>
                toggle.onValueChanged.AddListener(isOn => 
                OnToggleChanged(toggle, isOn)));
        }

        private void Start()
        {
            ForEachPair((toggle, lang) =>
            {
                if (lang == YG2.lang)
                    toggle.SetIsOnWithoutNotify(true);
            });
        }

        private void OnEnable()
        {
            ForEachPair((toggle, lang) =>
            {
                if (lang == YG2.lang)
                    toggle.SetIsOnWithoutNotify(true);
            });
        }

        private void FillMap()
        {
            foreach (Toggle toggle in GetComponentsInChildren<Toggle>(true))
            {
                _map[toggle] = toggle.gameObject.name.ToLower();
            }
        }

        private void ForEachPair(Action<Toggle, string> action)
        {
            if (action == null)
                return;

            foreach (var pair in _map)
            {
                if (pair.Key == null)
                    continue;

                action(pair.Key, pair.Value);
            }
        }

        private void OnToggleChanged(Toggle toggle, bool isOn)
        {
            if (isOn == false)
                return;

            if (_map.TryGetValue(toggle, out string lang))
                YG2.SwitchLanguage(lang);
        }

        private void OnDestroy()
        {
            ForEachPair((toggle, _) =>
            toggle.onValueChanged.RemoveAllListeners());
        }
    }
}