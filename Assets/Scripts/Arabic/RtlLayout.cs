using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RtlLayout : MonoBehaviour
{
    // Arabic text shaping for TextMeshPro
    private class Preprocessor : ITextPreprocessor
    {
        public string PreprocessText(string text)
        {
            return ArabicShaper.ForRightToLeftTMP(text);
        }
    }

    private readonly Preprocessor arabicPreprocessor =
        new Preprocessor();

    // Original RectTransform properties
    private struct RectState
    {
        public RectTransform rect;
        public Vector2 min;
        public Vector2 max;
        public Vector2 pivot;
        public Vector2 pos;
        
    }

    // Original TextMeshPro properties
    private struct TextState
    {
        public TMP_Text text;
        public TMP_FontAsset font;
        public bool rtl;
        public TextAlignmentOptions align;
        public Vector4 margin;
        public ITextPreprocessor preprocessor;
        public float fontSize;
    }

    // Original Legacy Text properties
    private class LegacyState
    {
        public Text text;
        public string value;
        public string shown;
        public Font font;
        public TextAnchor align;
    }

    // Original Layout Group properties
    private struct GroupState
    {
        public HorizontalOrVerticalLayoutGroup group;
        public TextAnchor align;
        public bool reverse;
        public int left;
        public int right;
    }

    // Original Slider properties
    private struct SliderState
    {
        public Slider slider;
        public Slider.Direction direction;
    }

    private readonly List<RectState> rects =
        new List<RectState>();

    private readonly List<TextState> texts =
        new List<TextState>();

    private readonly List<LegacyState> legacy =
        new List<LegacyState>();

    private readonly List<GroupState> groups =
        new List<GroupState>();

    private readonly List<SliderState> sliders =
        new List<SliderState>();

    private readonly Dictionary<RectTransform, Vector2>
        hotspotHomes =
            new Dictionary<RectTransform, Vector2>();

    private Transform toggleRoot;
    private Transform adminHotspot;

    private TMP_FontAsset arabicFont;
    private TMP_FontAsset englishFont;
    private Font arabicLegacyFont;

    private bool captured;
    private bool mirrored;

    // Capture original English layout once
    public void Capture(LanguageToggle toggle)
    {
        if (captured || toggle == null)
            return;

        captured = true;

        toggleRoot = toggle.transform;

        arabicFont = toggle.arabicFontAsset;
        englishFont = toggle.englishFontAsset;
        arabicLegacyFont = toggle.arabicLegacyFont;

        var ui = FindFirstObjectByType<UIManager>(
            FindObjectsInactive.Include
        );

        if (ui != null && ui.secretAdminButton != null)
        {
            adminHotspot = ui.secretAdminButton.transform;
        }

        // English fallback for Arabic font
        if (arabicFont != null && englishFont != null &&
            arabicFont != englishFont)
        {
            if (arabicFont.fallbackFontAssetTable == null)
            {
                arabicFont.fallbackFontAssetTable =
                    new List<TMP_FontAsset>();
            }

            if (!arabicFont.fallbackFontAssetTable
                .Contains(englishFont))
            {
                arabicFont.fallbackFontAssetTable
                    .Add(englishFont);
            }
        }

        Walk(transform);
    }

    // Exclude Admin Panel
    private static bool IsAdmin(Transform t)
    {
        return t.name == "AdminPanel";
    }

    // Exclude Idle Panel
    private static bool IsIdle(Transform t)
    {
        return t.name == "Idle Panel";
    }

    // Exclude language selector and admin hotspot
    private bool IsFixed(Transform t)
    {
        if (t == null)
            return true;

        // Keep Next and Previous buttons unchanged
        if (t.name == "Button (Pre)" ||
            t.name == "Button (Next)")
        {
            return true;
        }

        if (t == toggleRoot || t == adminHotspot)
            return true;

        if (toggleRoot != null &&
            t.IsChildOf(toggleRoot))
        {
            return true;
        }

        return false;
    }

    // Capture UI hierarchy
    private void Walk(Transform t)
    {
        if (IsAdmin(t) || IsIdle(t) || IsFixed(t))
            return;

        RecordText(t);

        var slider = t.GetComponent<Slider>();

        if (slider != null)
        {
            sliders.Add(new SliderState
            {
                slider = slider,
                direction = slider.direction
            });

            return;
        }

        var group =
            t.GetComponent<HorizontalOrVerticalLayoutGroup>();

        if (group != null)
        {
            groups.Add(new GroupState
            {
                group = group,
                align = group.childAlignment,
                reverse = group.reverseArrangement,
                left = group.padding.left,
                right = group.padding.right
            });
        }

        // Preserve photo cropping
        if (t.GetComponent<RectMask2D>() != null &&
            t.GetComponentsInChildren<TMP_Text>(true).Length == 0)
        {
            return;
        }

        if (t.GetComponent<Mask>() != null &&
            t.GetComponentsInChildren<TMP_Text>(true).Length == 0)
        {
            return;
        }

        foreach (Transform child in t)
        {
            if (IsAdmin(child) ||
                IsIdle(child) ||
                IsFixed(child))
            {
                continue;
            }

            var rect = child as RectTransform;

            if (rect != null && group == null)
            {
                rects.Add(new RectState
                {
                    rect = rect,
                    min = rect.anchorMin,
                    max = rect.anchorMax,
                    pivot = rect.pivot,
                    pos = rect.anchoredPosition
                });
            }

            Walk(child);
        }
    }

    // Save original font and alignment
    private void RecordText(Transform t)
    {
        var tmp = t.GetComponent<TMP_Text>();

        if (tmp != null)
        {
            texts.Add(new TextState
            {
                text = tmp,
                font = tmp.font,
                rtl = tmp.isRightToLeftText,
                align = tmp.alignment,
                margin = tmp.margin,
                preprocessor = tmp.textPreprocessor,
                fontSize = tmp.fontSize,
            });
        }

        var old = t.GetComponent<Text>();

        if (old != null)
        {
            legacy.Add(new LegacyState
            {
                text = old,
                value = old.text,
                shown = old.text,
                font = old.font,
                align = old.alignment
            });
        }
    }

    // Shape Arabic text on bilingual Idle Screen
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void FixIdleScreen()
    {
        var allTexts = FindObjectsByType<TMP_Text>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var tmp in allTexts)
        {
            if (!ArabicShaper.ContainsArabic(tmp.text))
                continue;

            bool idle = false;

            for (var p = tmp.transform;
                 p != null;
                 p = p.parent)
            {
                if (IsIdle(p))
                {
                    idle = true;
                    break;
                }
            }

            if (!idle)
                continue;

            tmp.textPreprocessor = new Preprocessor();
            tmp.isRightToLeftText = true;

            tmp.SetAllDirty();
            tmp.ForceMeshUpdate(false, true);
        }
    }

    // Main language switching method
    public void Apply(bool arabic)
    {
        if (!captured)
            return;

        bool directionChanged = arabic != mirrored;

        mirrored = arabic;

        if (directionChanged)
        {
            ApplyLayout(arabic);
        }

        ApplyText(arabic);

        MoveHotspots(arabic);

        if (directionChanged)
        {
            foreach (var swipe in
                GetComponentsInChildren<SwipeController>(true))
            {
                swipe.SetRightToLeft(arabic);
            }
        }

        Canvas.ForceUpdateCanvases();
    }

    // Mirror RectTransforms and Layout Groups
    private void ApplyLayout(bool arabic)
    {
        foreach (var s in rects)
        {
            if (s.rect == null)
                continue;

            s.rect.anchorMin = arabic
                ? new Vector2(1f - s.max.x, s.min.y)
                : s.min;

            s.rect.anchorMax = arabic
                ? new Vector2(1f - s.min.x, s.max.y)
                : s.max;

            s.rect.pivot = arabic
                ? new Vector2(1f - s.pivot.x, s.pivot.y)
                : s.pivot;

            s.rect.anchoredPosition = arabic
                ? new Vector2(-s.pos.x, s.pos.y)
                : s.pos;
        }

        // Layout Groups
        foreach (var s in groups)
        {
            if (s.group == null)
                continue;

            bool horizontal =
                s.group is HorizontalLayoutGroup;

            int a = (int)s.align;

            s.group.childAlignment = arabic
                ? (TextAnchor)(a / 3 * 3 + 2 - a % 3)
                : s.align;

            s.group.reverseArrangement =
                arabic && horizontal
                    ? !s.reverse
                    : s.reverse;

            s.group.padding.left =
                arabic ? s.right : s.left;

            s.group.padding.right =
                arabic ? s.left : s.right;

            LayoutRebuilder.MarkLayoutForRebuild(
                (RectTransform)s.group.transform
            );
        }

        // Sliders
        foreach (var s in sliders)
        {
            if (s.slider == null)
                continue;

            Slider.Direction direction = s.direction;

            if (arabic)
            {
                if (direction ==
                    Slider.Direction.LeftToRight)
                {
                    direction =
                        Slider.Direction.RightToLeft;
                }
                else if (direction ==
                         Slider.Direction.RightToLeft)
                {
                    direction =
                        Slider.Direction.LeftToRight;
                }
            }

            s.slider.SetDirection(direction, false);
        }
    }

    // Switch fonts, alignment and text direction
    private void ApplyText(bool arabic)
    {
        // TextMeshPro
        foreach (var s in texts)
        {
            TMP_Text tmp = s.text;

            if (tmp == null)
                continue;

            if (IsFixed(tmp.transform))
                continue;

            // Always restore original English properties
            tmp.textPreprocessor = s.preprocessor;
            tmp.isRightToLeftText = s.rtl;
            tmp.font = s.font;
            tmp.alignment = s.align;
            tmp.margin = s.margin;

            // Apply Arabic properties
            if (arabic)
            {
                if (arabicFont != null)
                {
                    tmp.font = arabicFont;
                }

                tmp.text = ArabicShaper.ToArabicNumbers(tmp.text);
                bool containsArabic =
                    ArabicShaper.ContainsArabic(tmp.text);

                tmp.textPreprocessor = containsArabic
                    ? arabicPreprocessor
                    : null;

                tmp.isRightToLeftText = containsArabic;

                if (tmp.horizontalAlignment ==
                    HorizontalAlignmentOptions.Left)
                {
                    tmp.horizontalAlignment =
                        HorizontalAlignmentOptions.Right;
                }
                else if (tmp.horizontalAlignment ==
                         HorizontalAlignmentOptions.Right)
                {
                    tmp.horizontalAlignment =
                        HorizontalAlignmentOptions.Left;
                }

                tmp.margin = new Vector4(
                    s.margin.z,
                    s.margin.y,
                    s.margin.x,
                    s.margin.w
                );
            }
            tmp.enableAutoSizing = false;
            tmp.fontSize = s.fontSize;
            tmp.SetAllDirty();
            tmp.ForceMeshUpdate(false, true);
        }

        // Legacy Text
        foreach (var s in legacy)
        {
            if (s.text == null)
                continue;

            if (IsFixed(s.text.transform))
                continue;

            // Detect new content loaded from JSON
            if (s.text.text != s.shown)
            {
                s.value = s.text.text;
            }

            // Restore original properties
            s.text.font = s.font;
            s.text.alignment = s.align;

            if (arabic)
            {
                if (arabicLegacyFont != null)
                {
                    s.text.font = arabicLegacyFont;
                }

                s.shown = ArabicShaper.ContainsArabic(s.value)
                    ? ArabicShaper.ForLegacyText(s.value)
                    : s.value;

                int a = (int)s.align;

                s.text.alignment =
                    (TextAnchor)(a / 3 * 3 + 2 - a % 3);
            }
            else
            {
                s.shown = s.value;
            }

            s.text.text = s.shown;
            s.text.SetAllDirty();
        }
    }

    // Preserve 3D ingot hotspot positions
    private void MoveHotspots(bool arabic)
    {
        var ingots = FindObjectsByType<IngotManager>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var ingot in ingots)
        {
            if (ingot.ingotRawImage == null)
                continue;

            var view = ingot.ingotRawImage.rectTransform;

            int index = rects.FindIndex(
                r => r.rect == view
            );

            if (index < 0)
                continue;

            float shift = -2f * rects[index].pos.x;

            foreach (var entry in ingot.hotspots)
            {
                if (entry.hotspotButton == null)
                    continue;

                var rect =
                    (RectTransform)entry.hotspotButton.transform;

                if (rect.parent != view.parent)
                    continue;

                if (!hotspotHomes.TryGetValue(
                    rect, out Vector2 home))
                {
                    int i = rects.FindIndex(
                        r => r.rect == rect
                    );

                    if (i < 0)
                        continue;

                    home = rects[i].pos;

                    hotspotHomes[rect] = home;

                    var state = rects[i];

                    rects.RemoveAt(i);

                    rect.anchorMin = state.min;
                    rect.anchorMax = state.max;
                    rect.pivot = state.pivot;
                }

                rect.anchoredPosition = arabic
                    ? home + new Vector2(shift, 0f)
                    : home;
            }
        }
    }
}