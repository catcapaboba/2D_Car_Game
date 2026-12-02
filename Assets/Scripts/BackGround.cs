using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Multi-layer infinite 2D parallax background controller.
/// Supports full-screen sky fitting, seamless horizontal tiling, vertical parallax clamping,
/// per-level color atmosphere, and auto-configuration from existing back1/back2/back3 children.
/// </summary>
[DefaultExecutionOrder(10)]
public class BackGround : MonoBehaviour
{
    [Serializable]
    public class ParallaxLayer
    {
        public string name = "Layer";
        public Sprite sprite;
        [Range(0f, 1f)] public float followX = 0.85f;
        [Range(0f, 1f)] public float followY = 0.85f;
        public float yOffset = 0f;
        public float maxVerticalDrift = 2.2f;
        public float scale = 1.2f;
        public int sortingOrder = -90;
        public Color tint = Color.white;

        [Header("Tiling & Fitting")]
        public bool fitCameraFullScreen = false;
        public bool tileHorizontally = true;
        public bool alternateFlipX = false;
        public float tileOverlap = 0.05f;

        [Header("Horizon Skirt (for layers with transparent bottom)")]
        public bool addBottomSkirt = false;
        public float skirtStartNormalizedY = -0.34f;
        public Color skirtColor = new Color(0.78f, 0.43f, 0.435f, 1f);
    }

    [Header("Camera & Atmosphere")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private bool overrideCameraBackgroundColor = true;
    [SerializeField] private Color cameraBackgroundColor = new Color(0.992f, 0.945f, 0.608f, 1f);

    [Header("Parallax Layers (back to front)")]
    [SerializeField] private List<ParallaxLayer> layers = new List<ParallaxLayer>();

    // Legacy serialized fields kept for Inspector backward compatibility
    [SerializeField, HideInInspector] private float followX = 0.8f;
    [SerializeField, HideInInspector] private float followY = 0.8f;

    private sealed class RuntimeLayer
    {
        public ParallaxLayer Config;
        public Transform Root;
        public readonly List<SpriteRenderer> Tiles = new List<SpriteRenderer>();
        public float TileStep;
        public float SpriteWidth;
        public float SpriteHeight;
    }

    private readonly List<RuntimeLayer> runtimeLayers = new List<RuntimeLayer>();
    private Vector3 initialCamPos;
    private bool initialized;
    private static Sprite solidPixelSprite;

    public Color CameraBackgroundColor
    {
        get => cameraBackgroundColor;
        set => cameraBackgroundColor = value;
    }

    private void Awake()
    {
        Initialize();
    }

    private void Start()
    {
        if (!initialized)
        {
            Initialize();
        }
        UpdateLayers();
    }

    private void LateUpdate()
    {
        if (!initialized)
        {
            Initialize();
            if (!initialized) return;
        }

        UpdateLayers();
    }

    /// <summary>
    /// Configures default 3-layer desert/mountain preset using the provided sprites.
    /// Called by editor tools or runtime fallback.
    /// </summary>
    public void ConfigureDefaultPreset(
        Sprite skySprite,
        Sprite cloudsSprite,
        Sprite mountainsSprite,
        int levelVariantIndex = 0)
    {
        layers.Clear();

        Color skyTint = Color.white;
        Color cloudsTint = Color.white;
        Color mountainsTint = Color.white;
        Color skirtTint = new Color(0.78f, 0.43f, 0.435f, 1f);
        Color camBg = new Color(0.992f, 0.945f, 0.608f, 1f);

        if (levelVariantIndex == 1)
        {
            // Level 2: Golden Canyon Sunset
            skyTint = new Color(1f, 0.90f, 0.84f, 1f);
            cloudsTint = new Color(1f, 0.94f, 0.86f, 1f);
            mountainsTint = new Color(0.96f, 0.86f, 0.84f, 1f);
            skirtTint = new Color(0.75f, 0.37f, 0.37f, 1f);
            camBg = new Color(0.992f, 0.851f, 0.510f, 1f);
        }
        else if (levelVariantIndex >= 2)
        {
            // Level 3: Warm Dusk Peaks
            skyTint = new Color(0.94f, 0.84f, 0.92f, 1f);
            cloudsTint = new Color(0.97f, 0.90f, 0.90f, 1f);
            mountainsTint = new Color(0.86f, 0.78f, 0.86f, 1f);
            skirtTint = new Color(0.67f, 0.34f, 0.37f, 1f);
            camBg = new Color(0.93f, 0.79f, 0.56f, 1f);
        }

        cameraBackgroundColor = camBg;
        overrideCameraBackgroundColor = true;

        if (skySprite != null)
        {
            layers.Add(new ParallaxLayer
            {
                name = "Sky_back1",
                sprite = skySprite,
                followX = 1f,
                followY = 1f,
                yOffset = 0f,
                maxVerticalDrift = 0f,
                scale = 1.15f,
                sortingOrder = -100,
                tint = skyTint,
                fitCameraFullScreen = true,
                tileHorizontally = false
            });
        }

        if (cloudsSprite != null)
        {
            layers.Add(new ParallaxLayer
            {
                name = "Clouds_back2",
                sprite = cloudsSprite,
                followX = 0.88f,
                followY = 0.90f,
                yOffset = -0.85f,
                maxVerticalDrift = 1.6f,
                scale = 1.18f,
                sortingOrder = -90,
                tint = cloudsTint,
                fitCameraFullScreen = false,
                tileHorizontally = true,
                alternateFlipX = true,
                tileOverlap = 0.45f
            });
        }

        if (mountainsSprite != null)
        {
            layers.Add(new ParallaxLayer
            {
                name = "Mountains_back3",
                sprite = mountainsSprite,
                followX = 0.70f,
                followY = 0.86f,
                yOffset = -1.25f,
                maxVerticalDrift = 2.0f,
                scale = 1.25f,
                sortingOrder = -80,
                tint = mountainsTint,
                fitCameraFullScreen = false,
                tileHorizontally = true,
                alternateFlipX = false,
                tileOverlap = 0.03f,
                addBottomSkirt = true,
                skirtStartNormalizedY = -0.34f,
                skirtColor = skirtTint
            });
        }
    }

    public void Initialize()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
        if (targetCamera == null) return;

        // Normalize parent transform so child parallax calculations stay clean in world space.
        transform.position = new Vector3(targetCamera.transform.position.x, targetCamera.transform.position.y, 0f);
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        initialCamPos = targetCamera.transform.position;

        if (overrideCameraBackgroundColor)
        {
            targetCamera.backgroundColor = cameraBackgroundColor;
        }

        if (layers == null || layers.Count == 0)
        {
            AutoPopulateFromChildren();
        }

        BuildRuntimeLayers();
        initialized = runtimeLayers.Count > 0;
        if (initialized)
        {
            UpdateLayers();
        }
    }

    private void AutoPopulateFromChildren()
    {
        Sprite sky = FindChildSprite("back1", "Sky");
        Sprite clouds = FindChildSprite("back2", "Clouds");
        Sprite mountains = FindChildSprite("back3", "Mountains");

        if (sky == null && clouds == null && mountains == null)
        {
            // Fallback for single custom child sprite
            SpriteRenderer anyRenderer = GetComponentInChildren<SpriteRenderer>(true);
            if (anyRenderer != null && anyRenderer.sprite != null)
            {
                layers.Add(new ParallaxLayer
                {
                    name = anyRenderer.gameObject.name,
                    sprite = anyRenderer.sprite,
                    followX = followX,
                    followY = followY,
                    scale = 1.15f,
                    sortingOrder = -90,
                    tileHorizontally = true
                });
            }
            return;
        }

        int sceneIndex = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        ConfigureDefaultPreset(sky, clouds, mountains, Mathf.Clamp(sceneIndex, 0, 2));
    }

    private Sprite FindChildSprite(string primaryPrefix, string secondaryPrefix)
    {
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith(primaryPrefix, StringComparison.OrdinalIgnoreCase)
                || child.name.StartsWith(secondaryPrefix, StringComparison.OrdinalIgnoreCase))
            {
                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    return sr.sprite;
                }
            }
        }
        return null;
    }

    private void BuildRuntimeLayers()
    {
        runtimeLayers.Clear();

        // Clear existing children (such as unconfigured editor placeholders) before spawning runtime tiles.
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (Application.isPlaying)
            {
                Destroy(child.gameObject);
            }
            else
            {
                DestroyImmediate(child.gameObject);
            }
        }

        foreach (ParallaxLayer layer in layers)
        {
            if (layer == null || layer.sprite == null) continue;

            GameObject rootGo = new GameObject(string.IsNullOrEmpty(layer.name) ? layer.sprite.name : layer.name);
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = Vector3.zero;

            RuntimeLayer runtime = new RuntimeLayer
            {
                Config = layer,
                Root = rootGo.transform,
                SpriteWidth = layer.sprite.bounds.size.x,
                SpriteHeight = layer.sprite.bounds.size.y
            };

            float effectiveScale = Mathf.Max(0.1f, layer.scale);
            float scaledWidth = runtime.SpriteWidth * effectiveScale;
            runtime.TileStep = Mathf.Max(1f, scaledWidth - layer.tileOverlap);

            int tileCount = layer.tileHorizontally ? 3 : 1;
            for (int t = 0; t < tileCount; t++)
            {
                GameObject tileGo = new GameObject($"{rootGo.name}_Tile_{t}");
                tileGo.transform.SetParent(rootGo.transform, false);
                tileGo.transform.localScale = new Vector3(effectiveScale, effectiveScale, 1f);

                SpriteRenderer sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sprite = layer.sprite;
                sr.color = layer.tint;
                sr.sortingOrder = layer.sortingOrder;

                if (layer.addBottomSkirt)
                {
                    CreateBottomSkirt(tileGo.transform, runtime, layer);
                }

                runtime.Tiles.Add(sr);
            }

            runtimeLayers.Add(runtime);
        }
    }

    private static void CreateBottomSkirt(Transform tileTransform, RuntimeLayer runtime, ParallaxLayer layer)
    {
        GameObject skirtGo = new GameObject("HorizonSkirt");
        skirtGo.transform.SetParent(tileTransform, false);

        float skirtHeight = 16f;
        float topLocalY = runtime.SpriteHeight * layer.skirtStartNormalizedY;
        skirtGo.transform.localPosition = new Vector3(0f, topLocalY - skirtHeight * 0.5f, 0f);
        skirtGo.transform.localScale = new Vector3(runtime.SpriteWidth + 0.08f, skirtHeight, 1f);

        SpriteRenderer skirtSr = skirtGo.AddComponent<SpriteRenderer>();
        skirtSr.sprite = GetSolidPixelSprite();
        skirtSr.color = layer.skirtColor;
        skirtSr.sortingOrder = layer.sortingOrder - 1;
    }

    private void UpdateLayers()
    {
        if (targetCamera == null) return;

        Vector3 camPos = targetCamera.transform.position;
        float camHalfH = targetCamera.orthographic ? targetCamera.orthographicSize : 5f;
        float camHalfW = camHalfH * Mathf.Max(0.5f, targetCamera.aspect);

        foreach (RuntimeLayer runtime in runtimeLayers)
        {
            ParallaxLayer cfg = runtime.Config;
            float baseScale = Mathf.Max(0.1f, cfg.scale);

            if (cfg.fitCameraFullScreen && runtime.Tiles.Count > 0)
            {
                SpriteRenderer skySr = runtime.Tiles[0];
                float neededW = camHalfW * 2f + 1.5f;
                float neededH = camHalfH * 2f + 1.5f;
                float scaleY = Mathf.Max(baseScale, neededH / Mathf.Max(0.1f, runtime.SpriteHeight));
                float scaleX = Mathf.Max(scaleY, neededW / Mathf.Max(0.1f, runtime.SpriteWidth));

                skySr.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                skySr.transform.position = new Vector3(camPos.x, camPos.y + cfg.yOffset, 0f);
                continue;
            }

            // Compute parallax origin anchored to initial camera position so there is zero drift accumulation.
            float camDeltaX = camPos.x - initialCamPos.x;
            float camDeltaY = camPos.y - initialCamPos.y;

            float originX = initialCamPos.x + camDeltaX * cfg.followX;
            float targetY = initialCamPos.y + cfg.yOffset + camDeltaY * cfg.followY;

            // Clamp vertical drift relative to camera so hills/valleys never reveal flat bottom edges.
            if (cfg.maxVerticalDrift > 0f)
            {
                float minAllowedY = (camPos.y + cfg.yOffset) - cfg.maxVerticalDrift;
                float maxAllowedY = (camPos.y + cfg.yOffset) + cfg.maxVerticalDrift;
                targetY = Mathf.Clamp(targetY, minAllowedY, maxAllowedY);
            }

            if (!cfg.tileHorizontally)
            {
                if (runtime.Tiles.Count > 0)
                {
                    runtime.Tiles[0].transform.position = new Vector3(originX, targetY, 0f);
                }
                continue;
            }

            // Ensure tileStep stays wide enough even on ultrawide aspect ratios or high speed zoom.
            float minTileWidth = Mathf.Max(runtime.TileStep, (camHalfW * 2f + 2f) * 0.52f);
            float scaleMultiplier = minTileWidth > runtime.TileStep
                ? (minTileWidth / Mathf.Max(0.1f, runtime.TileStep))
                : 1f;

            float effectiveScale = baseScale * scaleMultiplier;
            float effectiveStep = Mathf.Max(1f, runtime.SpriteWidth * effectiveScale - cfg.tileOverlap * scaleMultiplier);

            int centerIndex = Mathf.RoundToInt((camPos.x - originX) / effectiveStep);

            for (int i = 0; i < runtime.Tiles.Count; i++)
            {
                int slotOffset = i - (runtime.Tiles.Count / 2);
                int worldTileIndex = centerIndex + slotOffset;

                SpriteRenderer sr = runtime.Tiles[i];
                sr.transform.localScale = new Vector3(effectiveScale, effectiveScale, 1f);
                sr.transform.position = new Vector3(originX + worldTileIndex * effectiveStep, targetY, 0f);

                if (cfg.alternateFlipX)
                {
                    sr.flipX = (Mathf.Abs(worldTileIndex) % 2) == 1;
                }
            }
        }
    }

    private static Sprite GetSolidPixelSprite()
    {
        if (solidPixelSprite != null) return solidPixelSprite;

        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            name = "ParallaxSkirtPixel",
            wrapMode = TextureWrapMode.Clamp
        };
        Color[] pixels = { Color.white, Color.white, Color.white, Color.white };
        tex.SetPixels(pixels);
        tex.Apply();

        solidPixelSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 2f);
        return solidPixelSprite;
    }
}
