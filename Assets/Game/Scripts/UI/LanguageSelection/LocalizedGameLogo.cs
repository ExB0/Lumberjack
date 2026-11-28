using UnityEngine;
using UnityEngine.UI;
using YG;

namespace UI.LanguageSelection
{
    [RequireComponent(typeof(Image))]
    public sealed class LocalizedGameLogo : MonoBehaviour
    {
        [SerializeField] private Sprite _russian;
        [SerializeField] private Sprite _turkish;

        private Image _image;
        private Sprite _defaultLogo;

        private void Awake()
        {
            _image = GetComponent<Image>();
            _defaultLogo = _image.sprite;
        }

        private void OnEnable()
        {
            YG2.onSwitchLang += ApplyLanguage;
            ApplyLanguage(YG2.lang);
        }

        private void OnDisable()
        {
            YG2.onSwitchLang -= ApplyLanguage;
        }

        private void ApplyLanguage(string language)
        {
            _image.sprite = GetLogo(language);
        }

        private Sprite GetLogo(string language)
        {
            switch (language)
            {
                case "ru":
                    return _russian;

                case "tr":
                    return _turkish;

                default:
                    return _defaultLogo;
            }
        }
    }
}
