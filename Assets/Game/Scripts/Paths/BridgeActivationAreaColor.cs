using UnityEngine;

namespace Paths
{
    public class BridgeActivationAreaColor : MonoBehaviour
    {
        private static readonly int s_baseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int s_colorId = Shader.PropertyToID("_Color");

        [SerializeField] private Color _notEnoughMoneyColor = Color.red;
        [SerializeField] private Color _enoughMoneyColor = Color.white;
        [SerializeField] private Color _playerEnteredColor = Color.green;

        private MaterialPropertyBlock _propertyBlock;
        private Renderer _targetRenderer;
        private int _colorPropertyId;
        private SpriteRenderer _spriteRenderer;
        private bool _usesMaterialColor;

        private void Awake()
        {
            _targetRenderer = GetComponent<Renderer>();

            _propertyBlock = new MaterialPropertyBlock();

            if (_targetRenderer == null)
            {
                Debug.LogError(
                    "BridgeActivationAreaColor: не найден Renderer для смены цвета.",
                    this);

                enabled = false;
                return;
            }

            Material material = _targetRenderer.sharedMaterial;

            if (material == null)
            {
                _spriteRenderer = _targetRenderer as SpriteRenderer;

                if (_spriteRenderer == null)
                {
                    Debug.LogError(
                        "BridgeActivationAreaColor: у Renderer не назначен материал.",
                        this);
                    enabled = false;
                    return;
                }
            }
            else if (material.HasProperty(s_baseColorId))
            {
                _colorPropertyId = s_baseColorId;
                _usesMaterialColor = true;
            }
            else if (material.HasProperty(s_colorId))
            {
                _colorPropertyId = s_colorId;
                _usesMaterialColor = true;
            }
            else
            {
                _spriteRenderer = _targetRenderer as SpriteRenderer;

                if (_spriteRenderer != null)
                {
                    _propertyBlock = new MaterialPropertyBlock();
                    return;
                }

                Debug.LogError(
                    "BridgeActivationAreaColor: шейдер материала не содержит _BaseColor или _Color.",
                    this);

                enabled = false;
                return;
            }

            _propertyBlock = new MaterialPropertyBlock();
        }

        public void SetNotEnoughMoney()
        {
            SetColor(_notEnoughMoneyColor);
        }

        public void SetEnoughMoney()
        {
            SetColor(_enoughMoneyColor);
        }

        public void SetPlayerEntered()
        {
            SetColor(_playerEnteredColor);
        }

        public void DisableArea()
        {
            if (_targetRenderer != null)
            {
                _targetRenderer.gameObject.SetActive(false);
            }

            enabled = false;
        }

        private void SetColor(Color color)
        {
            if (!enabled || _targetRenderer == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            if (!_usesMaterialColor && _spriteRenderer != null)
            {
                _spriteRenderer.color = color;
                return;
            }

            _targetRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(_colorPropertyId, color);
            _targetRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}