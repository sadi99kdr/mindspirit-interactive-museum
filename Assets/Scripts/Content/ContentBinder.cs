using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Copies JSON content into the UI. Empty or missing values leave the existing text in place.
// Elements are found by their names in MainCanvas, so renaming them in Unity needs an update here.
public static class ContentBinder
{
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    private static T Find<T>() where T : UnityEngine.Object =>
        UnityEngine.Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    // The attract screen is bilingual, so it uses both files
    public static void ApplyAttract(KioskContentData english, KioskContentData arabic)
    {
        var ui = Find<UIManager>();
        if (ui == null || ui.idlePanel == null) return;
        var root = ui.idlePanel.transform;
        Set(root, "Title Text (TMP)", english.attract?.title);
        Set(root, "Touch To Start Button (Legacy)/Text (TMP)", english.attract?.touchToBegin);
        Set(root, "Text (TMP)", arabic.attract?.touchToBegin);
    }

    public static void Apply(KioskContentData c)
    {
        var ui = Find<UIManager>();
        if (ui == null || c == null) return;
        ApplyMenu(ui, c);
        ApplyTimeline(ui, c);
        ApplyIngot(ui, c);
        ApplyQuiz(ui, c);
    }

    private static void ApplyMenu(UIManager ui, KioskContentData c)
    {
        var m = c.mainMenu;
        if (m == null || ui.mainMenuSectionTabs == null) return;
        var root = ui.mainMenuSectionTabs.transform;
        Set(root, "Title Text", m.title);
        Set(root, "Title Text/SubTitle Text", m.subtitle);
        for (int i = 0; m.cards != null && i < m.cards.Length && i < 3; i++)
        {
            string section = $"Section {i + 1}/";
            Set(root, section + "Section Title", m.cards[i].title);
            Set(root, section + "Section Title (1)", m.cards[i].description);
            Set(root, section + "Button Explore/Text (TMP)", m.cards[i].cta);
        }
    }

    private static void ApplyTimeline(UIManager ui, KioskContentData c)
    {
        var t = c.timeline;
        if (t == null || ui.timelinePanel == null) return;
        var root = ui.timelinePanel.transform;
        Set(root, "TitleText (TMP)", t.title);
        Set(root, "SubTitle Text (1)", t.subtitle);
        SetLegacy(root, "Main Menu Button/Text (Legacy)", c.common?.mainMenuButton);

        var content = root.Find("Scroll View/Rect View/Cards Contents");
        if (content == null)
        {
            Debug.LogWarning("Timeline Cards Contents not found");
            return;
        }

        if (t.milestones == null)
        {
            Debug.LogWarning("Timeline milestones missing");
            return;
        }

        for (int i = 0; i < 6; i++)
        {
            var card = content.Find($"card{i + 1}");

            if (card == null)
            {
                Debug.LogWarning(
                    $"Timeline card not found: card{i + 1}"
                );
                continue;
            }

            if (i >= t.milestones.Length)
                continue;

            var item = t.milestones[i];
            Set(card, "Title Text (TMP)", $"{item.year}\n{item.title}");
            Set(card, "Text (TMP)", item.description);
            Debug.Log($"Timeline card{i + 1} updated: {item.title}");

            foreach (Transform child in card)
            {
                if (!child.name.StartsWith("Title Image Mask") || child.childCount == 0) continue;
                var image = child.GetChild(0).GetComponent<Image>();
                var sprite = LoadSprite(item.imagePath);
                if (image != null && sprite != null) Cover(image, sprite, (RectTransform)child);
            }
        }
    }

    private static void ApplyIngot(UIManager ui, KioskContentData c)
    {
        var g = c.ingot;
        if (g == null || ui.ingotPanel == null) return;
        var root = ui.ingotPanel.transform;
        Set(root, "TitleText (TMP)", g.title);
        Set(root, "TitleText (TMP)/SubTitleText", g.subtitle);
        Set(root, "Ingot view RawImage/Reset view Button (Legacy)/Reset Text", g.resetViewButton);
        if (!string.IsNullOrEmpty(g.rotateHint))
            Set(root, "Ingot view RawImage/Details", $"{g.rotateHint}     |     {g.zoomHint}");
        Set(root, "Footer/Tap Text (TMP)", g.footerHint);
        SetLegacy(root, "Footer/Main Menu Button/Text (Legacy)", c.common?.mainMenuButton);

        var manager = Find<IngotManager>();
        if (manager == null || g.hotspots == null) return;
        var list = new List<IngotManager.HotspotEntry>();
        for (int i = 0; i < manager.hotspots.Count; i++)
        {
            var old = manager.hotspots[i];
            var h = i < g.hotspots.Length ? g.hotspots[i] : null;
            list.Add(h == null ? old : new IngotManager.HotspotEntry
            {
                numberLabel = h.tag,
                categoryLabel = "",
                title = h.title,
                description = h.description,
                hotspotButton = old.hotspotButton
            });
        }
        manager.ApplyLocalizedHotspots(list);
    }

    private static void ApplyQuiz(UIManager ui, KioskContentData c)
    {
        var q = c.quiz;
        var manager = Find<QuizManager>();
        if (q == null || manager == null || ui.quizPanel == null) return;
        var root = ui.quizPanel.transform;
        Set(root, "TitleText (TMP)", q.title);
        Set(root, "TitleText (TMP)/SubTitle Text (2)", q.subtitle);
        SetAll(root, "Tap Text (TMP)", q.footerHint);
        foreach (var label in root.GetComponentsInChildren<Text>(true))
            if (label.transform.parent.name == "Main Menu Button")
                label.text = Pick(c.common?.mainMenuButton, label.text);

        int total = manager.questions.Count;
        for (int i = 0; i < total; i++)
        {
            var slide = manager.questions[i];
            if (slide.panel == null || q.questions == null || i >= q.questions.Length) continue;
            var data = q.questions[i];
            var panel = slide.panel.transform;
            Set(panel, "Q numText (TMP)", Format(q.progressFormat, i + 1, total));
            Set(panel, "Question Text", data.question);

            // An answer index outside the options would make the question impossible
            if (data.options != null && data.correctIndex >= 0 && data.correctIndex < data.options.Length
                && data.correctIndex < slide.optionButtons.Length)
                slide.correctOptionIndex = data.correctIndex;
            else
                Debug.LogWarning($"Quiz question {i + 1}: invalid options or correctIndex");

            for (int j = 0; j < slide.optionButtons.Length; j++)
            {
                var button = slide.optionButtons[j];
                if (button == null) continue;
                foreach (Transform child in button.transform)
                {
                    var text = child.GetComponent<TMP_Text>();
                    if (text == null) continue;
                    bool isAnswer = child.name == "Text (TMP)";
                    string[] source = isAnswer ? data.options : q.optionLabels;
                    if (source != null && j < source.Length) Write(text, source[j]);
                }
            }

            if (slide.nextButton != null)
            {
                var label = slide.nextButton.GetComponentInChildren<Text>(true);
                if (label != null) label.text = Pick(c.common?.nextButton, label.text);
            }
        }

        var r = q.results;
        if (r != null && manager.scorePanel != null)
        {
            var score = manager.scorePanel.transform;
            Set(score, "TitleText (TMP)", r.title);
            Set(score, "TitleText (TMP)/SubTitleText", r.subtitle);
            Set(score, "Score Contents/Your scoreText (TMP)", r.scoreLabel);
            SetLegacy(score, "Play Again Button (Legacy)/Text (Legacy)", r.playAgainButton);
            SetLegacy(score, "Main Menu Button (Legacy) (1)/Text (Legacy)", c.common?.mainMenuButtonForward);
        }
        manager.RefreshFeedback();
    }

    private static string Format(string format, int number, int total)
    {
        if (string.IsNullOrEmpty(format)) return null;
        try { return string.Format(format, number, total); }
        catch (FormatException) { Debug.LogWarning("Invalid quiz.progressFormat"); return null; }
    }

    private static string Pick(string value, string fallback) => string.IsNullOrEmpty(value) ? fallback : value;

    private static void Set(Transform root, string path, string value)
    {
        var target = root.Find(path);
        var text = target != null ? target.GetComponent<TMP_Text>() : null;
        if (text == null) { Debug.LogWarning($"Content target not found: {root.name}/{path}"); return; }
        Write(text, value);
    }

    private static void SetAll(Transform root, string name, string value)
    {
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            if (text.name == name) Write(text, value);
    }

    private static void SetLegacy(Transform root, string path, string value)
    {
        var target = root.Find(path);
        var text = target != null ? target.GetComponent<Text>() : null;
        if (text == null) { Debug.LogWarning($"Content target not found: {root.name}/{path}"); return; }
        text.text = Pick(value, text.text);
    }

    // Update content without changing the original font size
    private static void Write(TMP_Text text, string value)
    {
        if (text == null || string.IsNullOrEmpty(value))
            return;

        text.enableAutoSizing = false;
        text.text = value;
    }

    // Each image is loaded once and reused, so switching language does not grow memory
    private static Sprite LoadSprite(string relative)
    {
        if (string.IsNullOrEmpty(relative)) return null;
        if (sprites.TryGetValue(relative, out var cached)) return cached;

        Sprite sprite = null;
        try
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(File.ReadAllBytes(KioskConfigAndContentLoader.PathFor(relative))))
            {
                texture.wrapMode = TextureWrapMode.Clamp;
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }
            else
            {
                UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("Not a PNG or JPG: " + relative);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Could not load image {relative}: {ex.Message}");
        }
        sprites[relative] = sprite;
        return sprite;
    }

    // Fills the mask without stretching the picture; the overflow is cropped evenly
    private static void Cover(Image image, Sprite sprite, RectTransform mask)
    {
        image.sprite = sprite;
        var rect = image.rectTransform;
        Vector2 box = mask.rect.size;
        float scale = Mathf.Max(box.x / sprite.rect.width, box.y / sprite.rect.height);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = sprite.rect.size * scale;
    }
}
