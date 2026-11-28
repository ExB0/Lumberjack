using UnityEngine;
using TMPro;
using Loot;
using Player;

namespace UI
{
    [RequireComponent(typeof(CanvasGroup))]
    [RequireComponent(typeof(UnityEngine.UI.LayoutElement))]
    public class ResourceCounterUI : MonoBehaviour
    {
        [Header("Resource")]
        [SerializeField] private LootType _lootType;

        [SerializeField] private BackpackStacks _backpack;

        private CanvasGroup _group;
        private TMP_Text _amountText;
        private UnityEngine.UI.LayoutElement _layout;

        private void Awake()
        {
            if (!TryGetComponent(out _group))
            {
                _group = gameObject.AddComponent<CanvasGroup>();
            }

            if (!TryGetComponent(out _layout))
            {
                _layout = gameObject.AddComponent<
                                UnityEngine.UI.LayoutElement>();
            }

            _amountText = GetComponentInChildren<TMP_Text>(true);
        }

        private void Start()
        {
            Refresh();
        }

        private void OnEnable()
        {
            if (_backpack != null)
            {
                _backpack.ResourceChanged += OnResourceChanged;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (_backpack != null)
            {
                _backpack.ResourceChanged -= OnResourceChanged;
            }
        }

        private void Refresh()
        {
            UpdateAmount(
                _backpack != null
                    ? _backpack.GetAmount(_lootType)
                    : 0);
        }

        private void UpdateAmount(int amount)
        {
            bool visible = amount > 0;

            if (_amountText != null)
            {
                _amountText.text = visible
                                ? amount.ToString()
                                : string.Empty;
            }

            if (_group != null)
            {
                _group.alpha = visible ? 1f : 0f;
                _group.interactable = false;
                _group.blocksRaycasts = false;
            }

            if (_layout != null)
            {
                _layout.ignoreLayout = !visible;
            }
        }

        private void OnResourceChanged(LootType type, int amount)
        {
            if (type == _lootType)
            {
                UpdateAmount(amount);
            }
        }
    }
}