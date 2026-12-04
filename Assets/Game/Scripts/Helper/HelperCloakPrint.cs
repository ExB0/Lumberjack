using System;
using Loot;
using UnityEngine;

namespace Helper
{
    public sealed class HelperCloakPrint : MonoBehaviour
    {
        private const int AtlasColumns = 4;
        private const float TileSize = 1f / AtlasColumns;
        private const float TileInset = TileSize / 32f;
        private const float PrintScale = TileSize - (2f * TileInset);
        private static readonly int TextureTransform = Shader.PropertyToID("_MainTex_ST");

        [SerializeField] private SkinnedMeshRenderer _cloak;
        [SerializeField] private int _plainTile;
        [SerializeField] private ResourcePrint[] _prints = Array.Empty<ResourcePrint>();

        private MaterialPropertyBlock _properties;

        public void Show(LootType type)
        {
            int tile = _plainTile;
            foreach (ResourcePrint print in _prints)
            {
                if (print.Type == type)
                {
                    tile = print.Tile;
                    break;
                }
            }

            _properties ??= new MaterialPropertyBlock();

            _cloak.GetPropertyBlock(_properties);

            _properties.SetVector(
                TextureTransform,
                new Vector4(
                    PrintScale,
                    PrintScale,
                    ((tile % AtlasColumns) * TileSize) + TileInset,
                    ((tile / AtlasColumns) * TileSize) + TileInset));
            _cloak.SetPropertyBlock(_properties);
        }

        [Serializable]
        private struct ResourcePrint
        {
            public LootType Type;
            public int Tile;
        }
    }
}