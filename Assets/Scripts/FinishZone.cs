using UnityEngine;

/// <summary>
/// Finish line trigger that completes the level and displays a checkered finish flag marker.
/// </summary>
public class FinishZone : MonoBehaviour
{
    [SerializeField] private GameObject levelCompletePanel;
    [SerializeField] private bool spawnVisualFlag = true;

    private bool finished;
    private static Sprite checkeredFlagSprite;
    private static Sprite poleSprite;

    private void Awake()
    {
        if (spawnVisualFlag && transform.Find("FinishVisual") == null)
        {
            CreateFinishVisual();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (finished) return;

        bool isPlayer = (other.attachedRigidbody != null && other.attachedRigidbody.CompareTag("Player"))
            || other.transform.root.CompareTag("Player");

        if (!isPlayer) return;

        finished = true;
        RaceAudioManager.Instance?.PlayWin();

        if (RaceGameManager.Instance != null)
        {
            RaceGameManager.Instance.TriggerLevelComplete();
        }
        else
        {
            if (levelCompletePanel != null)
            {
                levelCompletePanel.SetActive(true);
            }
            Time.timeScale = 0f;
        }
    }

    private void CreateFinishVisual()
    {
        GameObject root = new GameObject("FinishVisual");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = Vector3.zero;

        // Pole
        GameObject poleGo = new GameObject("FlagPole");
        poleGo.transform.SetParent(root.transform, false);
        poleGo.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        poleGo.transform.localScale = new Vector3(0.16f, 4.2f, 1f);
        SpriteRenderer poleSr = poleGo.AddComponent<SpriteRenderer>();
        poleSr.sprite = GetPoleSprite();
        poleSr.color = new Color(0.92f, 0.92f, 0.95f, 1f);
        poleSr.sortingOrder = 0;

        // Checkered Flag Banner
        GameObject flagGo = new GameObject("CheckeredBanner");
        flagGo.transform.SetParent(root.transform, false);
        flagGo.transform.localPosition = new Vector3(1.1f, 2.85f, 0f);
        flagGo.transform.localScale = new Vector3(2.1f, 1.25f, 1f);
        SpriteRenderer flagSr = flagGo.AddComponent<SpriteRenderer>();
        flagSr.sprite = GetCheckeredFlagSprite();
        flagSr.sortingOrder = 1;
    }

    private static Sprite GetPoleSprite()
    {
        if (poleSprite != null) return poleSprite;

        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        poleSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 2f);
        return poleSprite;
    }

    private static Sprite GetCheckeredFlagSprite()
    {
        if (checkeredFlagSprite != null) return checkeredFlagSprite;

        const int cols = 8;
        const int rows = 5;
        const int cell = 8;
        int w = cols * cell;
        int h = rows * cell;

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool border = x < 2 || x >= w - 2 || y < 2 || y >= h - 2;
                if (border)
                {
                    tex.SetPixel(x, y, new Color(0.12f, 0.14f, 0.18f, 1f));
                }
                else
                {
                    bool isBlack = ((x / cell) + (y / cell)) % 2 == 0;
                    tex.SetPixel(x, y, isBlack ? new Color(0.12f, 0.14f, 0.18f, 1f) : Color.white);
                }
            }
        }

        tex.Apply();
        checkeredFlagSprite = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), w);
        return checkeredFlagSprite;
    }
}
