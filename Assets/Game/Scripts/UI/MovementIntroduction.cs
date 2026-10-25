using Controller;
using TMPro;
using UnityEngine;
using YG;

namespace UI
{
    public sealed class MovementIntroduction : MonoBehaviour
    {
        [SerializeField] private Mover _player;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private CanvasGroup _group;
        private Vector3 _previous;
        private float _distance;
        private bool _finished;
        private float _fade = 1;
        private void OnEnable()
        {
            _previous = _player.transform.position;
            _panel.SetActive(!_finished);
            _group.blocksRaycasts = false;
            _group.interactable = false;
            RefreshDevice();
            YG2.onGetSDKData += RefreshDevice;
            YG2.onSwitchLang += RefreshText;
        }
        private void OnDisable()
        {
            YG2.onGetSDKData -= RefreshDevice;
            YG2.onSwitchLang -= RefreshText;
        }
        public void RefreshDevice() => RefreshText(YG2.lang);
        private void RefreshText(string language)
        {
            bool touch = MovementDevice.UseTouch;
            _text.text = language == "ru"
                ? (touch ? "Коснись свободного места и тяни палец, чтобы двигаться" : "Нажми WASD или стрелки, чтобы двигаться")
                : language == "tr"
                    ? (touch ? "Hareket etmek için boş bir alana dokun ve sürükle" : "Hareket etmek için WASD veya yön tuşlarını kullan")
                    : (touch ? "Touch an empty area and drag to move" : "Use WASD or arrow keys to move");
        }
        private void Update()
        {
            if (!_panel.activeSelf) return;
            Vector3 position = _player.transform.position;
            Vector3 delta = position - _previous;delta.y = 0;
            _previous = position;
            // A real displacement with input, rather than just pressing against an obstacle.
            if (!_finished && _player.IsMoving && delta.magnitude < 1f)
            {
                _distance += delta.magnitude;
                _finished = _distance >= 1.2f;
            }
            if (!_finished) return;
            _fade = Mathf.MoveTowards(_fade, 0, Time.unscaledDeltaTime * 3);
            _group.alpha = _fade;
            if (_fade <= 0) _panel.SetActive(false);
        }
    }
}
