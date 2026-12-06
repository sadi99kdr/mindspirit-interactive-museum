using UnityEngine;
using UnityEngine.UI;
public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject idlePanel;
    public GameObject mainMenuPanel;
    public GameObject mainMenuSectionTabs;
    public GameObject timelinePanel;
    public GameObject ingotPanel;
    public GameObject quizPanel;
    public GameObject languageToggle;
    public GameObject adminPanel;
    public GameObject askNoorBtn;

    [Header("Ask Noor AI")]
    public GameObject askNoorPanel;
    public NoorAIManager noorAIManager;

    [Header("3D Objects")]
    public GameObject ingot3DObject;

    [Header("Admin")]
    public AdminPanel adminPanelController;
    public Button secretAdminButton;
    public int requiredAdminTaps = 5;
    public float adminTapResetWindow = 2f;

    [Header("Smooth Fade")]
    public float fadeDuration = 0.25f;

    [Header("Idle Timer (seconds)")]
    public float idleTimeout = 75f;

    private float timer;
    private int adminTapCount;
    private float adminTapTimer;

    private bool isNoorOpen;

    void Awake()
    {
        ReadIdleTimeout();

        if (secretAdminButton != null)
            secretAdminButton.onClick.AddListener(
                OnSecretAdminButtonClicked);

        if (adminPanelController != null)
            adminPanelController.OnTimeoutSaved +=
                HandleAdminTimeoutSaved;
    }

    // READ IDLE TIMEOUT
    void ReadIdleTimeout()
    {
        var loader =
            KioskConfigAndContentLoader.Instance;

        if (loader != null)
            idleTimeout =
                loader.Config.idleTimeoutSeconds;
    }

    void OnDestroy()
    {
        if (adminPanelController != null)
            adminPanelController.OnTimeoutSaved -=
                HandleAdminTimeoutSaved;

        if (secretAdminButton != null)
            secretAdminButton.onClick.RemoveListener(
                OnSecretAdminButtonClicked);
    }

    void Start()
    {
        ShowAttractScreen(true);
    }

    // IDLE TIMER
    void Update()
    {
        UpdateAdminTapWindow();

        bool userTouched =
            Input.GetMouseButtonDown(0) ||
            Input.touchCount > 0;

        // ADMIN PANEL TIMEOUT

        if (adminPanel != null &&
            adminPanel.activeSelf)
        {
            timer = userTouched || Input.anyKeyDown
                ? 0f
                : timer + Time.unscaledDeltaTime;

            if (timer >= idleTimeout)
                ShowAttractScreen(false);

            return;
        }

        // IDLE SCREEN INTERACTION

        if (idlePanel != null &&
            idlePanel.activeSelf)
        {
            if (userTouched)
            {
                timer = 0f;
                ShowMainMenu();
            }

            return;
        }

        // PAUSE IDLE TIMER WHEN NOOR IS BUSY

        if (isNoorOpen &&
            noorAIManager != null &&
            noorAIManager.IsBusy)
        {
            timer = 0f;
            return;
        }

        // RESET TIMER ON USER INTERACTION

        if (userTouched)
        {
            timer = 0f;
            return;
        }

        timer += Time.unscaledDeltaTime;

        if (timer >= idleTimeout)
        {
            timer = 0f;
            ShowAttractScreen(false);
        }
    }

    private void LateUpdate()
    {
        if (askNoorBtn == null)
            return;

        bool hideButton =
            (idlePanel != null && idlePanel.activeSelf) ||
            (adminPanel != null && adminPanel.activeSelf) ||
            (askNoorPanel != null && askNoorPanel.activeSelf);

        if (askNoorBtn.activeSelf != !hideButton)
            askNoorBtn.SetActive(!hideButton);
    }

    // ADMIN TAP WINDOW
    void UpdateAdminTapWindow()
    {
        if (adminTapCount <= 0)
            return;

        adminTapTimer += Time.unscaledDeltaTime;

        if (adminTapTimer > adminTapResetWindow)
        {
            adminTapCount = 0;
            adminTapTimer = 0f;
        }
    }

    void OnSecretAdminButtonClicked()
    {
        Debug.Log(
            "Secret button clicked! Count: " +
            (adminTapCount + 1));

        timer = 0f;
        adminTapCount++;
        adminTapTimer = 0f;

        if (adminTapCount >= requiredAdminTaps)
        {
            adminTapCount = 0;
            adminTapTimer = 0f;

            ShowAdminPanel();
        }
    }

    void HandleAdminTimeoutSaved(
        int newTimeoutSeconds)
    {
        idleTimeout = newTimeoutSeconds;
        timer = 0f;
    }

    // ADMIN PANEL
    public void ShowAdminPanel()
    {
        timer = 0f;

        if (isNoorOpen && noorAIManager != null)
            noorAIManager.ResetNoor();

        SetPanel(languageToggle, false, false);
        SetPanel(adminPanel, true, false);
        
    }

    public void HideAdminPanel()
    {
        timer = 0f;

        ReadIdleTimeout();

        SetPanel(adminPanel, false, false);
    }

    // ATTRACT SCREEN
    public void ShowAttractScreen()
    {
        ShowAttractScreen(false);
    }

    void ShowAttractScreen(bool instant)
    {
        timer = 0f;

        CloseNoorPanel(instant);

        SetPanel(idlePanel, true, instant);
        SetPanel(mainMenuPanel, false, instant);
        SetPanel(mainMenuSectionTabs, false, instant);
        SetPanel(timelinePanel, false, instant);
        SetPanel(ingotPanel, false, instant);
        SetPanel(quizPanel, false, instant);
        SetPanel(languageToggle, false, instant);
        SetPanel(adminPanel, false, instant);

        SetIngot3DActive(false);

        // RESET DEFAULT LANGUAGE

        if (LanguageToggle.Instance != null)
            LanguageToggle.Instance.ResetToDefault();
    }

    // MAIN MENU
    public void ShowMainMenu()
    {
        timer = 0f;

        CloseNoorPanel(false);

        SetPanel(idlePanel, false, false);
        SetPanel(mainMenuPanel, true, false);
        SetPanel(mainMenuSectionTabs, true, false);
        SetPanel(timelinePanel, false, false);
        SetPanel(ingotPanel, false, false);
        SetPanel(quizPanel, false, false);
        SetPanel(languageToggle, true, false);
        SetPanel(adminPanel, false, false);

        SetIngot3DActive(false);
    }

    // TIMELINE
    public void ShowTimeline()
    {
        timer = 0f;

        CloseNoorPanel(false);

        SetPanel(idlePanel, false, false);
        SetPanel(mainMenuPanel, true, false);
        SetPanel(mainMenuSectionTabs, false, false);
        SetPanel(timelinePanel, true, false);
        SetPanel(ingotPanel, false, false);
        SetPanel(quizPanel, false, false);
        SetPanel(languageToggle, true, false);
        SetPanel(adminPanel, false, false);

        SetIngot3DActive(false);
    }

    // INGOT PANEL
    public void ShowIngotPanel()
    {
        timer = 0f;

        CloseNoorPanel(false);

        SetPanel(idlePanel, false, false);
        SetPanel(mainMenuPanel, true, false);
        SetPanel(mainMenuSectionTabs, false, false);
        SetPanel(timelinePanel, false, false);
        SetPanel(ingotPanel, true, false);
        SetPanel(quizPanel, false, false);
        SetPanel(languageToggle, true, false);
        SetPanel(adminPanel, false, false);

        SetIngot3DActive(true);

        var ingot =
            FindFirstObjectByType<IngotManager>(
                FindObjectsInactive.Include);

        if (ingot != null)
            ingot.ResetView();
    }

    // QUIZ PANEL
    public void ShowQuizPanel()
    {
        timer = 0f;

        CloseNoorPanel(false);

        SetPanel(idlePanel, false, false);
        SetPanel(mainMenuPanel, true, false);
        SetPanel(mainMenuSectionTabs, false, false);
        SetPanel(timelinePanel, false, false);
        SetPanel(ingotPanel, false, false);
        SetPanel(quizPanel, true, false);
        SetPanel(languageToggle, true, false);
        SetPanel(adminPanel, false, false);

        SetIngot3DActive(false);

        var quiz =
            FindFirstObjectByType<QuizManager>(
                FindObjectsInactive.Include);

        if (quiz != null)
            quiz.RestartQuiz();
    }

    // ASK NOOR PANEL
    public void ShowAskNoorPanel()
    {
        if (askNoorPanel == null)
        {
            Debug.LogWarning(
                "Ask Noor Panel is not assigned.");
            return;
        }

        timer = 0f;
        isNoorOpen = true;

        SetPanel(idlePanel, false, false);
        SetPanel(mainMenuPanel, true, false);
        SetPanel(mainMenuSectionTabs, false, false);
        SetPanel(timelinePanel, false, false);
        SetPanel(ingotPanel, false, false);
        SetPanel(quizPanel, false, false);
        SetPanel(languageToggle, true, false);
        SetPanel(adminPanel, false, false);

        SetIngot3DActive(false);

        bool wasActive = askNoorPanel.activeInHierarchy;

        SetPanel(askNoorPanel, true, false);

        // OnEnable resets Noor when opening an inactive panel.
        // Reset manually if the panel was already active.

        if (wasActive && noorAIManager != null)
            noorAIManager.ResetNoor();
    }

    // CLOSE ASK NOOR PANEL
    private void CloseNoorPanel(bool instant)
    {
        isNoorOpen = false;

        if (askNoorPanel != null &&
            askNoorPanel.activeInHierarchy &&
            noorAIManager != null)
        {
            noorAIManager.ResetNoor();
        }

        SetPanel(askNoorPanel, false, instant);
    }

    // INGOT 3D OBJECT
    void SetIngot3DActive(bool active)
    {
        if (ingot3DObject != null)
            ingot3DObject.SetActive(active);
    }

    // SMOOTH PANEL TRANSITION
    void SetPanel(
        GameObject panel,
        bool show,
        bool instant)
    {
        if (panel == null)
            return;

        CanvasGroup cg =
            panel.GetComponent<CanvasGroup>();

        if (cg == null)
            cg = panel.AddComponent<CanvasGroup>();

        LeanTween.cancel(panel);

        if (show)
        {
            panel.SetActive(true);

            cg.blocksRaycasts = true;
            cg.interactable = true;

            if (instant)
            {
                cg.alpha = 1f;
            }
            else
            {
                cg.alpha = 0f;

                LeanTween.alphaCanvas(
                    cg, 1f, fadeDuration)
                    .setIgnoreTimeScale(true);
            }
        }
        else
        {
            cg.blocksRaycasts = false;
            cg.interactable = false;

            if (!panel.activeSelf || instant)
            {
                cg.alpha = 0f;
                panel.SetActive(false);
            }
            else
            {
                LeanTween.alphaCanvas(
                    cg, 0f, fadeDuration)
                    .setIgnoreTimeScale(true)
                    .setOnComplete(
                        () => panel.SetActive(false));
            }
        }
    }
}