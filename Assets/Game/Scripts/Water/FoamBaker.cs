using UnityEngine;

namespace Water
{
    [ExecuteAlways]
    public class FoamBaker : MonoBehaviour
    {
        [Header("Коллайдеры")]
        public Collider waterCollider;
        public Collider terrainCollider;

        [Header("Границы карты")]
        public float padding = 5f;
        public Vector2 manualWorldMin = new(-50, -50);
        public Vector2 manualWorldMax = new(50, 50);
        public bool useManualBounds;

        [Header("Разрешение карты")]
        [Range(64, 2048)]
        public int resolution = 512;

        [Header("Плотность сэмплов")]
        [Range(64, 512)]
        public int samplesPerAxis = 256;

        [Header("Высота рейкаста")]
        public float rayStartHeight = 100f;
        public float rayDistance = 200f;

        [Header("Контакт воды с берегом")]
        [Range(0.05f, 2f)]
        public float contactRadius = 0.5f;

        [Range(4, 16)]
        public int contactProbes = 8;

        [Header("Обновление")]
        public bool bakeEveryFrame;

        [Header("Отладка")]
        public bool debugLog = true;

        [Header("Render Texture")]
        public RenderTexture foamMap;

        private static readonly int FoamMapID =
            Shader.PropertyToID("_FoamMap");

        private static readonly int FoamMapMinID =
            Shader.PropertyToID("_FoamMapMin");

        private static readonly int FoamMapSizeID =
            Shader.PropertyToID("_FoamMapSize");

        private Vector2 _worldMin;
        private Vector2 _worldMax;

        private void OnEnable()
        {
            EnsureRT();
            Bake();
        }

        private void OnValidate()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            EnsureRT();

            if (!Application.isPlaying)
            {
                Bake();
            }
        }

        private void Update()
        {
            if (bakeEveryFrame &&
                Application.isPlaying)
            {
                Bake();
            }
        }

        [ContextMenu("Bake Now")]
        private void BakeNow()
        {
            EnsureRT();
            Bake();
        }

        [ContextMenu("Save FoamMap as PNG")]
        private void SaveFoamMapAsPNG()
        {
            if (foamMap == null)
            {
                return;
            }

            RenderTexture previous =
                RenderTexture.active;

            RenderTexture.active =
                foamMap;

            Texture2D texture =
                new(
                    foamMap.width,
                    foamMap.height,
                    TextureFormat.R8,
                    false
                );

            texture.ReadPixels(
                new Rect(
                    0,
                    0,
                    foamMap.width,
                    foamMap.height
                ),
                0,
                0
            );

            texture.Apply();

            string path =
                Application.dataPath +
                "/FoamMap_debug.png";

            System.IO.File.WriteAllBytes(
                path,
                texture.EncodeToPNG()
            );

            RenderTexture.active =
                previous;

            Debug.Log(
                $"[FoamBaker] Сохранено: {path}"
            );

            DestroyImmediate(texture);
        }

        private bool ComputeWorldBounds()
        {
            if (useManualBounds)
            {
                _worldMin =
                    manualWorldMin;

                _worldMax =
                    manualWorldMax;

                return true;
            }

            if (waterCollider == null ||
                terrainCollider == null)
            {
                Debug.LogWarning(
                    "[FoamBaker] " +
                    "waterCollider или terrainCollider " +
                    "не назначены."
                );

                return false;
            }

            Bounds bounds =
                waterCollider.bounds;

            bounds.Encapsulate(
                terrainCollider.bounds
            );

            _worldMin =
                new Vector2(
                    bounds.min.x - padding,
                    bounds.min.z - padding
                );

            _worldMax =
                new Vector2(
                    bounds.max.x + padding,
                    bounds.max.z + padding
                );

            return true;
        }

        private void EnsureRT()
        {
            if (foamMap != null &&
                foamMap.width == resolution &&
                foamMap.height == resolution)
            {
                return;
            }

            if (foamMap != null)
            {
                foamMap.Release();
            }

            foamMap =
                new RenderTexture(
                    resolution,
                    resolution,
                    0,
                    RenderTextureFormat.R8
                );

            foamMap.name =
                "FoamMap";

            foamMap.wrapMode =
                TextureWrapMode.Clamp;

            foamMap.filterMode =
                FilterMode.Bilinear;

            foamMap.Create();
        }

        private void Bake()
        {
            if (!ComputeWorldBounds())
            {
                return;
            }

            EnsureRT();

            float sizeX =
                _worldMax.x -
                _worldMin.x;

            float sizeZ =
                _worldMax.y -
                _worldMin.y;

            Color32[] pixels =
                new Color32[
                    resolution *
                    resolution
                ];

            for (int i = 0;
                 i < pixels.Length;
                 i++)
            {
                pixels[i] =
                    new Color32(
                        0,
                        0,
                        0,
                        byte.MaxValue
                    );
            }

            int waterHits = 0;
            int contactHits = 0;

            int blockSize =
                Mathf.Max(
                    1,
                    resolution /
                    samplesPerAxis
                );

            for (int y = 0;
                 y < samplesPerAxis;
                 y++)
            {
                for (int x = 0;
                     x < samplesPerAxis;
                     x++)
                {
                    float u =
                        (x + 0.5f) /
                        samplesPerAxis;

                    float v =
                        (y + 0.5f) /
                        samplesPerAxis;

                    float worldX =
                        _worldMin.x +
                        u * sizeX;

                    float worldZ =
                        _worldMin.y +
                        v * sizeZ;

                    Vector3 origin =
                        new(
                            worldX,
                            rayStartHeight,
                            worldZ
                        );

                    bool water =
                        Physics.Raycast(
                            origin,
                            Vector3.down,
                            out RaycastHit waterHit,
                            rayDistance,
                            ~0,
                            QueryTriggerInteraction.Collide
                        ) &&
                        waterHit.collider ==
                        waterCollider;

                    if (!water)
                    {
                        continue;
                    }

                    waterHits++;

                    bool contact =
                        IsNearTerrain(
                            worldX,
                            worldZ
                        );

                    if (!contact)
                    {
                        continue;
                    }

                    contactHits++;

                    int pixelX =
                        Mathf.Clamp(
                            (int)(u * resolution),
                            0,
                            resolution - 1
                        );

                    int pixelY =
                        Mathf.Clamp(
                            (int)(v * resolution),
                            0,
                            resolution - 1
                        );

                    for (int by = 0;
                         by < blockSize;
                         by++)
                    {
                        for (int bx = 0;
                             bx < blockSize;
                             bx++)
                        {
                            int px =
                                Mathf.Clamp(
                                    pixelX + bx,
                                    0,
                                    resolution - 1
                                );

                            int py =
                                Mathf.Clamp(
                                    pixelY + by,
                                    0,
                                    resolution - 1
                                );

                            pixels[
                                py *
                                resolution +
                                px
                            ] =
                                new Color32(
                                    byte.MaxValue,
                                    byte.MaxValue,
                                    byte.MaxValue,
                                    byte.MaxValue
                                );
                        }
                    }
                }
            }

            if (debugLog)
            {
                Debug.Log(
                    $"[FoamBaker] " +
                    $"water={waterHits}, " +
                    $"contact={contactHits}"
                );
            }

            Texture2D texture =
                new(
                    resolution,
                    resolution,
                    TextureFormat.R8,
                    false
                );

            texture.SetPixels32(
                pixels
            );

            texture.Apply();

            RenderTexture previous =
                RenderTexture.active;

            RenderTexture.active =
                foamMap;

            GL.Clear(
                true,
                true,
                Color.black
            );

            Graphics.Blit(
                texture,
                foamMap
            );

            RenderTexture.active =
                previous;

            DestroyImmediate(texture);

            Shader.SetGlobalTexture(
                FoamMapID,
                foamMap
            );

            Shader.SetGlobalVector(
                FoamMapMinID,
                new Vector4(
                    _worldMin.x,
                    _worldMin.y,
                    0,
                    0
                )
            );

            Shader.SetGlobalVector(
                FoamMapSizeID,
                new Vector4(
                    sizeX,
                    sizeZ,
                    0,
                    0
                )
            );
        }

        private bool IsNearTerrain(
            float worldX,
            float worldZ
        )
        {
            for (int i = 0;
                 i < contactProbes;
                 i++)
            {
                float angle =
                    i *
                    Mathf.PI *
                    2f /
                    contactProbes;

                float x =
                    worldX +
                    Mathf.Cos(angle) *
                    contactRadius;

                float z =
                    worldZ +
                    Mathf.Sin(angle) *
                    contactRadius;

                Vector3 origin =
                    new(
                        x,
                        rayStartHeight,
                        z
                    );

                bool terrain =
                    Physics.Raycast(
                        origin,
                        Vector3.down,
                        out RaycastHit hit,
                        rayDistance,
                        ~0,
                        QueryTriggerInteraction.Collide
                    ) &&
                    hit.collider ==
                    terrainCollider;

                if (terrain)
                {
                    return true;
                }
            }

            return false;
        }
    }
}