using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using YG;

namespace UI.LanguageSelection
{
    public class LanguageSwitcher : MonoBehaviour
    {
        private readonly Dictionary<Toggle, string> _map = new();
        private readonly Dictionary<Toggle, UnityEngine.Events.UnityAction<bool>> _listeners = new();

        private void Awake()
        {
            FillMap();
            Subscribe();
        }

        private void OnEnable()
        {
            UpdateSelection();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void FillMap()
        {
            _map.Clear();

            foreach (Toggle toggle in GetComponentsInChildren<Toggle>(true))
            {
                if (toggle == null)
                {
                    continue;
                }

                _map[toggle] = toggle.gameObject.name.ToLowerInvariant();
            }
        }

        private void Subscribe()
        {
            foreach (var pair in _map)
            {
                Toggle toggle = pair.Key;

                UnityEngine.Events.UnityAction<bool> listener =
                    isOn => OnToggleChanged(toggle, isOn);

                _listeners[toggle] = listener;
                toggle.onValueChanged.AddListener(listener);
            }
        }

        private void Unsubscribe()
        {
            foreach (var pair in _listeners)
            {
                if (pair.Key != null)
                {
                    pair.Key.onValueChanged.RemoveListener(pair.Value);
                }
            }

            _listeners.Clear();
        }

        private void UpdateSelection()
        {
            foreach (var pair in _map)
            {
                if (pair.Key != null)
                {
                    pair.Key.SetIsOnWithoutNotify(pair.Value == YG2.lang);
                }
            }
        }

        private void OnToggleChanged(Toggle toggle, bool isOn)
        {
            if (!isOn)
            {
                return;
            }

            if (_map.TryGetValue(toggle, out string lang) && lang != YG2.lang)
            {
                YG2.SwitchLanguage(lang);
            }
        }
    }
}