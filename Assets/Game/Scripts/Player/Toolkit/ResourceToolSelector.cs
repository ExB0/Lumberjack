using Loot;
using UnityEngine;

namespace Player.Toolkit
{
    public sealed class ResourceToolSelector : MonoBehaviour
    {
        [Header("Tools under this holder")]
        [SerializeField] private Transform _woodTool;

        [SerializeField] private Transform _stoneTool;

        [SerializeField] private Transform _crystalTool;

        private Transform _selectedTool;

        public bool IsPickaxeSelected =>
            _selectedTool != null &&
            (_selectedTool == _stoneTool || _selectedTool == _crystalTool);

        private void Awake()
        {
            HideAllTools();
        }

        public void Configure(
            Transform woodTool,
            Transform stoneTool,
            Transform crystalTool)
        {
            Hide();
            _woodTool = woodTool;
            _stoneTool = stoneTool;
            _crystalTool = crystalTool;
            HideAllTools();
        }

        public bool ShowFor(LootType lootType)
        {
            Transform tool = GetTool(lootType);

            if (tool == null)
            {
                Debug.LogWarning($"{nameof(ResourceToolSelector)} on {name} has no tool assigned for {lootType}.", this);
                Hide();
                return false;
            }

            if (_selectedTool != null && _selectedTool != tool)
            {
                ToolDamageHitbox oldHitbox = _selectedTool.GetComponent<ToolDamageHitbox>();
                if (oldHitbox != null)
                {
                    oldHitbox.SetHitWindow(false);
                }

                _selectedTool.gameObject.SetActive(false);
            }

            _selectedTool = tool;
            _selectedTool.gameObject.SetActive(true);
            return true;
        }

        public bool SetHitWindow(bool isOpen)
        {
            if (_selectedTool == null)
            {
                return false;
            }

            ToolDamageHitbox hitbox = _selectedTool.GetComponent<ToolDamageHitbox>();
            if (hitbox == null)
            {
                return false;
            }

            hitbox.SetHitWindow(isOpen);
            return true;
        }

        public bool IsSelected(ToolDamageHitbox hitbox)
        {
            if (_selectedTool == null || hitbox == null)
            {
                return false;
            }

            return _selectedTool.GetComponent<ToolDamageHitbox>() == hitbox;
        }

        public void Hide()
        {
            SetHitWindow(false);
            HideAllTools();
        }

        private Transform GetTool(LootType lootType)
        {
            switch (lootType)
            {
                case LootType.Wood:
                case LootType.Bamboo:
                case LootType.Birch:
                case LootType.Palm:
                case LootType.Spruce:
                    return _woodTool;

                case LootType.Stone:
                case LootType.Iron:
                case LootType.Amber:
                    return _stoneTool;

                case LootType.Crystal:
                case LootType.Gold:
                    return _crystalTool;

                default:
                    return null;
            }
        }

        private void HideAllTools()
        {
            SetInactive(_woodTool);
            SetInactive(_stoneTool);
            SetInactive(_crystalTool);

            _selectedTool = null;
        }

        private static void SetInactive(Transform tool)
        {
            if (tool != null && tool.gameObject.activeSelf)
            {
                tool.gameObject.SetActive(false);
            }
        }
    }
}
