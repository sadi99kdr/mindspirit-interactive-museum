using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuizManager : MonoBehaviour
{
    [System.Serializable]
    public class QuestionSlide
    {
        public GameObject panel;        
        public Button[] optionButtons;
        public int correctOptionIndex;
        public Button nextButton;
    }
    [Header("Quiz Progress")]
    public Slider progressSlider;
    public TextMeshProUGUI progressText;


    [Header("Quiz Setup")]
    public List<QuestionSlide> questions; 

    [Header("Option Sprites")]
    public Sprite correctSprite;          
    public Sprite wrongSprite;

    [Header("Score Screen")]
    public GameObject scorePanel;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI feedbackText;
    public Button playAgainButton;        

    private int currentQuestionIndex = 0;
    private int score = 0;
    private bool hasAnswered = false;

    private Dictionary<Button, Sprite> defaultSprites = new Dictionary<Button, Sprite>();

    void Awake()
    {
        CacheDefaultSprites();
        SetupButtons();
    }

    void Start()
    {
        RestartQuiz();
    }

    private void UpdateProgress()
    {
        int current = currentQuestionIndex + 1;
        int total = questions.Count;

        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = total;
            progressSlider.value = current;
        }

        if (progressText != null)
        {
            var language = LanguageToggle.Instance;

            var format = language != null
                ? language.GetActiveContent()?.quiz?.progressFormat
                : null;

            if (string.IsNullOrEmpty(format))
                format = "QUESTION {0} OF {1}";

            string value = string.Format(format, current, total);

            if (ArabicShaper.ContainsArabic(value))
            {
                value = ToArabicNumbers(value);
            }
            progressText.text = value;
        }
    }

    private string ToArabicNumbers(string text)
    {
        string english = "0123456789";
        string arabic = "٠١٢٣٤٥٦٧٨٩";

        for (int i = 0; i < 10; i++)
        {
            text = text.Replace(english[i], arabic[i]);
        }

        return text;
    }

    void CacheDefaultSprites()
    {
        defaultSprites.Clear();

        foreach (var q in questions)
        {
            if (q.optionButtons == null) continue;

            foreach (var btn in q.optionButtons)
            {
                if (btn != null && btn.image != null && !defaultSprites.ContainsKey(btn))
                {
                    defaultSprites.Add(btn, btn.image.sprite);
                }
            }
        }
    }

    void SetupButtons()
    {
        for (int i = 0; i < questions.Count; i++)
        {
            int qIndex = i;

            for (int j = 0; j < questions[qIndex].optionButtons.Length; j++)
            {
                int optIndex = j;
                Button btn = questions[qIndex].optionButtons[j];

                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => OnOptionSelected(qIndex, optIndex));
                }
            }

            if (questions[qIndex].nextButton != null)
            {
                questions[qIndex].nextButton.onClick.RemoveAllListeners();
                questions[qIndex].nextButton.onClick.AddListener(NextQuestion);
            }
        }

        if (playAgainButton != null)
        {
            playAgainButton.onClick.RemoveAllListeners();
            playAgainButton.onClick.AddListener(RestartQuiz);
        }
    }

    // Reset
    public void RestartQuiz()
    {
        // 1. Reset tracking variables
        score = 0;
        currentQuestionIndex = 0;
        hasAnswered = false;

        // 2. Hide and clear Score Screen
        if (scorePanel != null)
            scorePanel.SetActive(false);

        if (scoreText != null)
            scoreText.text = $"0 / {questions.Count}";

        if (feedbackText != null)
            feedbackText.text = string.Empty;

        // 3. Reset all 5 question panels, option sprites, interactability, and Next buttons
        foreach (var q in questions)
        {
            if (q.panel != null)
                q.panel.SetActive(false);

            if (q.nextButton != null)
                q.nextButton.gameObject.SetActive(false);

            if (q.optionButtons != null)
            {
                foreach (var btn in q.optionButtons)
                {
                    if (btn == null) continue;

                    btn.interactable = true;

                    if (btn.image != null && defaultSprites.TryGetValue(btn, out Sprite origSprite))
                    {
                        btn.image.sprite = origSprite;
                    }
                }
            }
        }

        // 4. Open Question 1
        if (questions.Count > 0)
            ShowQuestion(0);
    }

    void ShowQuestion(int index)
    {
        currentQuestionIndex = index;
        hasAnswered = false;

        if (questions[index].panel != null)
            questions[index].panel.SetActive(true);

        if (questions[index].nextButton != null)
            questions[index].nextButton.gameObject.SetActive(false);

        UpdateProgress();
    }

    void OnOptionSelected(int qIndex, int selectedIndex)
    {
        if (hasAnswered) return;
        hasAnswered = true;

        QuestionSlide currentQ = questions[qIndex];
        int correctIndex = currentQ.correctOptionIndex;

        if (selectedIndex == correctIndex)
        {
            score++;
            SetButtonSprite(currentQ.GetOptionButton(selectedIndex), correctSprite);
        }
        else
        {
            SetButtonSprite(currentQ.GetOptionButton(selectedIndex), wrongSprite);
            SetButtonSprite(currentQ.GetOptionButton(correctIndex), correctSprite);
        }

        foreach (var btn in currentQ.optionButtons)
        {
            if (btn != null)
                btn.interactable = false;
        }

        if (currentQ.nextButton != null)
            currentQ.nextButton.gameObject.SetActive(true);
    }

    void SetButtonSprite(Button btn, Sprite newSprite)
    {
        if (btn != null && btn.image != null && newSprite != null)
        {
            btn.image.sprite = newSprite;
        }
    }

    public void NextQuestion()
    {
        if (questions[currentQuestionIndex].panel != null)
            questions[currentQuestionIndex].panel.SetActive(false);

        currentQuestionIndex++;

        if (currentQuestionIndex < questions.Count)
        {
            ShowQuestion(currentQuestionIndex);
        }
        else
        {
            ShowScoreScreen();
        }
    }

    void ShowScoreScreen()
    {
        if (scorePanel != null)
            scorePanel.SetActive(true);

        RefreshFeedback();
    }

    public void RefreshFeedback()
    {
        if (currentQuestionIndex < questions.Count)
            UpdateProgress();

        if (scorePanel == null || !scorePanel.activeSelf)
            return;

        var language = LanguageToggle.Instance;

        string format = language != null
            ? language.GetActiveContent()?.quiz?.progressFormat
            : null;

        bool isArabic = ArabicShaper.ContainsArabic(format);

        // Score number
        if (scoreText != null)
        {
            string value = $"{score}/{questions.Count}";

            scoreText.textPreprocessor = null;
            scoreText.isRightToLeftText = false;

            scoreText.text = isArabic
                ? ArabicShaper.ToArabicNumbers(value)
                : value;
        }

        // Feedback message
        if (feedbackText != null)
        {
            string message = GetFeedbackMessage(score);

            feedbackText.textPreprocessor = null;
            feedbackText.isRightToLeftText = isArabic;

            feedbackText.text = isArabic
                ? ArabicShaper.ForRightToLeftTMP(message)
                : message;

            feedbackText.ForceMeshUpdate(true, true);
        }
    }

    string GetFeedbackMessage(int finalScore)
    {
        var language = LanguageToggle.Instance;

        var results = language != null
            ? language.GetActiveContent()?.quiz?.results
            : null;

        if (results?.feedbackMessages != null &&
            finalScore >= 0 &&
            finalScore < results.feedbackMessages.Length)
        {
            return results.feedbackMessages[finalScore];
        }

        return string.Empty;
    }
}

static class QuestionSlideExtensions
{
    public static Button GetOptionButton(this QuizManager.QuestionSlide slide, int index)
    {
        if (slide != null && slide.optionButtons != null && index >= 0 && index < slide.optionButtons.Length)
            return slide.optionButtons[index];
        return null;
    }
}