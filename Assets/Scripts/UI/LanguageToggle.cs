using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LanguageToggle : MonoBehaviour
{
    public static LanguageToggle Instance { get; private set; }

    [Header("Language Selector")]
    [SerializeField] private RectTransform handler;
    [SerializeField] private float handlerOffset = 94f;

    [Header("Font Settings")]
    public TMP_FontAsset arabicFontAsset;
    public TMP_FontAsset englishFontAsset;
    public Font arabicLegacyFont;

    private RtlLayout layout;
    private KioskConfigAndContentLoader loader;

    public bool IsArabic { get; private set; }

    public event Action<bool> OnLanguageChanged;

    [Header("Toggle Settings")]
    [SerializeField] private float clickDelay = 0.6f;

    private float nextAllowedClick = 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        if (handler == null)
        {
            handler = transform.Find("handler")
                as RectTransform;
        }

        if (handler != null)
        {
            LayoutElement element =
                handler.GetComponent<LayoutElement>();

            if (element == null)
            {
                element = handler.gameObject
                    .AddComponent<LayoutElement>();
            }

            element.ignoreLayout = true;

            Image image = handler.GetComponent<Image>();

            if (image != null)
                image.raycastTarget = false;
        }
        else
        {
            Debug.LogWarning("Handler is not assigned!");
        }

        Canvas canvas = GetComponentInParent<Canvas>(true);

        if (canvas != null)
        {
            GameObject root = canvas.rootCanvas.gameObject;

            layout = root.GetComponent<RtlLayout>();

            if (layout == null)
            {
                layout = root.AddComponent<RtlLayout>();
            }

            layout.Capture(this);
        }
        else
        {
            Debug.LogWarning("Main Canvas not found!");
        }
    }

    private void Start()
    {
        loader = KioskConfigAndContentLoader.Instance;

        if (loader != null)
        {
            loader.OnContentReloaded += RefreshCurrentLanguage;
        }

        if (arabicFontAsset == null)
        {
            Debug.LogWarning("Arabic TMP Font is not assigned!");
        }

        ResetToDefault();
    }

    public void Toggle()
    {
        if (Time.unscaledTime < nextAllowedClick)
            return;

        nextAllowedClick = Time.unscaledTime + clickDelay;

        SetArabic(!IsArabic);
    }

    public void SetEnglish()
    {
        SetArabic(false);
    }

    public void SetArabicLanguage()
    {
        SetArabic(true);
    }

    public void SetArabic(bool arabic)
    {
        IsArabic = arabic;

        ApplyLanguage();

        OnLanguageChanged?.Invoke(IsArabic);
    }

    private void ApplyLanguage()
    {
        // Load fresh content from JSON
        ContentBinder.Apply(GetActiveContent());

        // Apply fonts, shaping and layout
        if (layout != null)
        {
            layout.Apply(IsArabic);
        }

        // Notify Unity UI to update its layout
        Canvas.ForceUpdateCanvases();

        // Move handler after layout update
        UpdateHandler();

        Debug.Log(
            "Current Language: " +
            (IsArabic ? "Arabic" : "English")
        );
    }

    private void UpdateHandler()
    {
        if (handler == null)
            return;

        Vector2 position = handler.anchoredPosition;

        position.x = IsArabic
            ? handlerOffset
            : -handlerOffset;

        handler.anchoredPosition = position;

        Debug.Log("Handler X: " + position.x);
    }

    public KioskContentData GetActiveContent()
    {
        var currentLoader =
            KioskConfigAndContentLoader.Instance;

        if (currentLoader == null)
        {
            return new KioskContentData();
        }

        return currentLoader.GetContent(IsArabic);
    }

    public void RefreshCurrentLanguage()
    {
        ApplyLanguage();

        OnLanguageChanged?.Invoke(IsArabic);
    }

    public void ResetToDefault()
    {
        var currentLoader =
            KioskConfigAndContentLoader.Instance;

        bool defaultArabic =
            currentLoader != null &&
            currentLoader.Config != null &&
            string.Equals(
                currentLoader.Config.defaultLanguage,
                "AR",
                StringComparison.OrdinalIgnoreCase
            );

        SetArabic(defaultArabic);
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        if (loader != null)
        {
            loader.OnContentReloaded -= RefreshCurrentLanguage;
        }

        Instance = null;
    }
}