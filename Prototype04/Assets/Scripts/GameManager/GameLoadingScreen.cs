using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Opaque black mask + LOADING in the in-game TMP font.
/// Scene load uses Unity LoadSceneAsync; shader warmup is capped at 5 seconds.
/// </summary>
public class GameLoadingScreen : MonoBehaviour
{
    public const string GameSceneName = "0514Scene";
    private const string GameFontName = "MerchantLedger-Rough SDF";

    public static GameLoadingScreen Instance { get; private set; }
    public static bool HasCompletedOnce { get; private set; }

    [SerializeField] private string sceneToLoad = GameSceneName;
    [SerializeField] private bool loadGameScene;
    [SerializeField] private TMP_FontAsset loadingFont;
    [SerializeField] private float minWarmupSeconds = 1f;
    [SerializeField] private float maxWarmupSeconds = 5f;
    [SerializeField] private float stableFrameMs = 40f;
    [SerializeField] private int stableFrameCount = 8;
    [SerializeField] private float fadeOutSeconds = 0.4f;

    private CanvasGroup group;
    private Image barFill;
    private TextMeshProUGUI label;
    private Texture2D blackTexture;
    private Sprite blackSprite;
    private bool covering = true;

    public static bool IsCovering => Instance != null && Instance.covering;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateIfMissing()
    {
        if (HasCompletedOnce || Instance != null) return;
        if (SceneManager.GetActiveScene().name == GameSceneName)
            Create(false);
    }

    public static GameLoadingScreen Create(bool loadGameScene)
    {
        if (Instance != null) return Instance;
        var go = new GameObject("GameLoadingScreen");
        var screen = go.AddComponent<GameLoadingScreen>();
        screen.loadGameScene = loadGameScene;
        return screen;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildUI();
        StartCoroutine(Run());
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (blackSprite != null)
            Destroy(blackSprite);
        if (blackTexture != null)
            Destroy(blackTexture);
    }

    private IEnumerator Run()
    {
        covering = true;
        SetProgress(0f);

        if (loadGameScene)
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneToLoad);
            if (op == null)
            {
                Debug.LogError("GameLoadingScreen: failed to load " + sceneToLoad);
            }
            else
            {
                while (!op.isDone)
                {
                    SetProgress(Mathf.Clamp01(op.progress / 0.9f) * 0.85f);
                    yield return null;
                }
            }
        }

        if (loadingFont == null)
            ApplyFont(ResolveGameFont());

        SetProgress(0.85f);
        yield return null;
        yield return null;

        float elapsed = 0f;
        int stable = 0;
        while (elapsed < maxWarmupSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            SetProgress(0.85f + 0.15f * Mathf.Clamp01(elapsed / maxWarmupSeconds));

            if (elapsed >= minWarmupSeconds && Time.unscaledDeltaTime * 1000f <= stableFrameMs)
            {
                stable++;
                if (stable >= stableFrameCount)
                    break;
            }
            else
            {
                stable = 0;
            }

            yield return null;
        }

        SetProgress(1f);
        yield return FadeOut();
        covering = false;
        HasCompletedOnce = true;
        Destroy(gameObject);
    }

    private void SetProgress(float value)
    {
        value = Mathf.Clamp01(value);
        if (barFill != null)
            barFill.fillAmount = value;
        if (label != null)
            label.text = "loading";
    }

    private IEnumerator FadeOut()
    {
        if (group == null) yield break;
        float start = group.alpha;
        for (float t = 0f; t < fadeOutSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, 0f, t / fadeOutSeconds);
            yield return null;
        }
        group.alpha = 0f;
    }

    private void BuildUI()
    {
        blackTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        blackTexture.wrapMode = TextureWrapMode.Clamp;
        blackTexture.filterMode = FilterMode.Point;
        blackTexture.SetPixels(new[] { Color.black, Color.black, Color.black, Color.black });
        blackTexture.Apply(false, true);
        blackSprite = Sprite.Create(blackTexture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 2f);

        var canvasGo = new GameObject("LoadingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        canvas.pixelPerfect = false;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
            | AdditionalCanvasShaderChannels.Normal
            | AdditionalCanvasShaderChannels.Tangent;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = canvasGo.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = true;
        group.ignoreParentGroups = true;

        Image mask = CreateImage(canvasGo.transform, "BlackMask", blackSprite);
        Stretch(mask.rectTransform);
        mask.rectTransform.offsetMin = new Vector2(-200f, -200f);
        mask.rectTransform.offsetMax = new Vector2(200f, 200f);
        mask.color = Color.black;
        mask.raycastTarget = true;

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(canvasGo.transform, false);
        label = labelGo.GetComponent<TextMeshProUGUI>();
        label.text = "loading";
        label.fontSize = 50;
        label.fontStyle = FontStyles.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        var labelRt = label.rectTransform;
        labelRt.anchorMin = new Vector2(0.5f, 0.5f);
        labelRt.anchorMax = new Vector2(0.5f, 0.5f);
        labelRt.pivot = new Vector2(0.5f, 0.5f);
        labelRt.anchoredPosition = new Vector2(0f, 24f);
        labelRt.sizeDelta = new Vector2(1200f, 100f);
        ApplyFont(ResolveGameFont());

        Image barBg = CreateImage(canvasGo.transform, "BarBackground", blackSprite);
        var barBgRt = barBg.rectTransform;
        barBgRt.anchorMin = new Vector2(0.5f, 0.5f);
        barBgRt.anchorMax = new Vector2(0.5f, 0.5f);
        barBgRt.pivot = new Vector2(0.5f, 0.5f);
        barBgRt.anchoredPosition = new Vector2(0f, -28f);
        barBgRt.sizeDelta = new Vector2(420f, 4f);
        barBg.color = new Color(1f, 1f, 1f, 0.2f);
        barBg.raycastTarget = false;

        barFill = CreateImage(canvasGo.transform, "BarFill", blackSprite);
        var fillRt = barFill.rectTransform;
        fillRt.anchorMin = new Vector2(0.5f, 0.5f);
        fillRt.anchorMax = new Vector2(0.5f, 0.5f);
        fillRt.pivot = new Vector2(0.5f, 0.5f);
        fillRt.anchoredPosition = new Vector2(0f, -28f);
        fillRt.sizeDelta = new Vector2(420f, 4f);
        barFill.color = Color.white;
        barFill.raycastTarget = false;
        barFill.type = Image.Type.Filled;
        barFill.fillMethod = Image.FillMethod.Horizontal;
        barFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        barFill.fillAmount = 0f;
    }

    private void ApplyFont(TMP_FontAsset font)
    {
        if (label == null || font == null) return;
        loadingFont = font;
        label.font = font;
        if (font.material != null)
            label.fontSharedMaterial = font.material;
    }

    private TMP_FontAsset ResolveGameFont()
    {
        if (loadingFont != null) return loadingFont;

        TMP_FontAsset[] loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
        for (int i = 0; i < loaded.Length; i++)
        {
            TMP_FontAsset font = loaded[i];
            if (font != null && font.name == GameFontName)
                return font;
        }

        TextMeshProUGUI[] texts = FindObjectsOfType<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null && texts[i].font != null)
                return texts[i].font;
        }

        return TMP_Settings.defaultFontAsset;
    }

    private static Image CreateImage(Transform parent, string name, Sprite sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.color = Color.white;
        return image;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
