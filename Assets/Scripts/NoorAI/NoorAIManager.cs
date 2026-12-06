using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class NoorAIManager : MonoBehaviour
{
    public enum VoiceState
    {
        Ready,
        Listening,
        Thinking,
        Speaking,
        Offline
    }

    [Header("Voice Interaction")]
    public Button voiceButton;
    public Image stateIcon;
    public TMP_Text statusText;
    public TMP_Text instructionText;
    public waveBarAnimation waveform;

    [Header("Icons")]
    public Sprite microphoneIcon;
    public Sprite thinkingIcon;
    public Sprite speakerIcon;

    [Header("Answer Panel")]
    public TMP_Text questionText;
    public TMP_Text answerText;
    public TMP_Text microphoneStatus;

    [Header("Buttons")]
    public Button askAgainButton;
    public Button stopButton;
    public TMP_Text stopButtonText;

    [Header("AI Components")]
    public OpenAIService openAIService;
    public MicrophoneRecorder microphoneRecorder;
    public AudioSource audioSource;

    [Header("Error Panel")]
    public GameObject errorPanel;
    public TMP_Text errorTitle;
    public TMP_Text errorDescription;
    public Button retryButton;

    [Header("Recording Settings")]
    public float minimumRecordingTime = 0.5f;

    private VoiceState currentState;
    private Coroutine processRoutine;
    private AudioClip generatedAudio;
    private float recordingStartTime;
    private bool hasCompletedAnswer;
    private bool lastLanguage;

    public bool IsBusy =>
    currentState == VoiceState.Listening ||
    currentState == VoiceState.Thinking ||
    currentState == VoiceState.Speaking;

    private bool IsArabic =>
        LanguageToggle.Instance != null &&
        LanguageToggle.Instance.IsArabic;

    private class ArabicPreprocessor : ITextPreprocessor
    {
        public string PreprocessText(string text)
        {
            return ArabicShaper.ForRightToLeftTMP(
                ArabicShaper.ToArabicNumbers(text));
        }
    }

    private readonly ArabicPreprocessor arabicPreprocessor =
        new ArabicPreprocessor();

    private void Awake()
    {
        if (voiceButton != null)
            voiceButton.onClick.AddListener(OnVoiceClick);
        if (askAgainButton != null)
            askAgainButton.onClick.AddListener(ResetNoor);

        if (retryButton != null)
            retryButton.onClick.AddListener(ResetNoor);
    }

    private void OnEnable()
    {
        lastLanguage = IsArabic;
        ResetNoor();
    }

    private void Update()
    {
        // Reset when language changes
        if (lastLanguage != IsArabic)
        {
            lastLanguage = IsArabic;
            ResetNoor();
            return;
        }

        // Automatically stop after maximum recording time
        if (currentState == VoiceState.Listening)
        {
            if (Time.realtimeSinceStartup - recordingStartTime
                >= microphoneRecorder.maxRecordingSeconds)
            {
                FinishRecording();
            }
        }
    }

    // RESET NOOR
    public void ResetNoor()
    {
        CancelInteraction();

        if (errorPanel != null)
            errorPanel.SetActive(false);

        hasCompletedAnswer = false;

        WriteText(questionText, Local(
            "Your question will appear here.",
            "سيظهر سؤالك هنا."));

        WriteText(answerText, Local(
            "Noor's answer will appear here.",
            "ستظهر إجابة نور هنا."));

        SetState(VoiceState.Ready);
    }

    // MICROPHONE BUTTON
    public void OnVoiceClick()
    {
        switch (currentState)
        {
            case VoiceState.Ready:
            case VoiceState.Offline:

                BeginRecording();
                break;

            case VoiceState.Listening:

                if (Time.realtimeSinceStartup -
                    recordingStartTime >= minimumRecordingTime)
                {
                    FinishRecording();
                }

                break;
        }
    }

    // START RECORDING
    private void BeginRecording()
    {
        ResetNoor();

        if (openAIService == null || microphoneRecorder == null)
        {
            ShowError("Required AI components are not assigned.");
            return;
        }

        if (!openAIService.IsConfigured)
        {
            ShowError("Groq API key is missing.");
            return;
        }

        if (Application.internetReachability ==
            NetworkReachability.NotReachable)
        {
            ShowError("No internet connection.");
            return;
        }

        if (!microphoneRecorder.StartRecording())
        {
            ShowError("Microphone could not start.");
            return;
        }

        recordingStartTime = Time.realtimeSinceStartup;

        SetState(VoiceState.Listening);

        Debug.Log("Noor: Listening started.");
    }

    // STOP RECORDING
    private void FinishRecording()
    {
        byte[] wavData =
            microphoneRecorder.StopRecording();

        if (wavData == null || wavData.Length <= 44)
        {
            ShowError("No audio recorded.");
            return;
        }

        Debug.Log("Noor: Recorded bytes = " +
                  wavData.Length);

        SetState(VoiceState.Thinking);

        processRoutine =
            StartCoroutine(ProcessQuestion(wavData));
    }

    // COMPLETE AI PROCESS
    private IEnumerator ProcessQuestion(byte[] wavData)
    {
        bool arabic = IsArabic;

        string question = null;
        string answer = null;
        string error = null;

        // STEP 1: SPEECH TO TEXT

        Debug.Log("Noor: Sending audio to Groq.");

        yield return openAIService.SpeechToText(
            wavData,
            arabic,
            result => question = result,
            message => error = message
        );

        if (!string.IsNullOrEmpty(error) ||
            string.IsNullOrWhiteSpace(question))
        {
            processRoutine = null;

            ShowError(error ?? "No speech detected.");

            yield break;
        }

        WriteText(questionText, question);

        Debug.Log("Noor: Question received: " + question);

        // STEP 2: GENERATE ANSWER

        error = null;

        Debug.Log("Noor: Generating AI answer.");

        yield return openAIService.GenerateAnswer(
            question,
            arabic,
            result => answer = result,
            message => error = message
        );

        if (!string.IsNullOrEmpty(error) ||
            string.IsNullOrWhiteSpace(answer))
        {
            processRoutine = null;

            ShowError(error ?? "AI answer is empty.");

            yield break;
        }

        WriteText(answerText, answer);

        Debug.Log("Noor: Answer received: " + answer);



        // STEP 3: TEXT TO SPEECH
        error = null;
        Debug.Log("Noor: Generating Windows TTS voice.");

        yield return openAIService.TextToSpeech(
            answer,
            clip => generatedAudio = clip,
            message => error = message
        );

        if (!string.IsNullOrEmpty(error) || generatedAudio == null)
        {
            processRoutine = null;
            ShowError("Voice generation failed: " +
                (error ?? "No audio generated."));
            yield break;
        }

        if (audioSource == null || !audioSource.isActiveAndEnabled)
        {
            processRoutine = null;
            ShowError("Voice playback unavailable: AudioSource missing or disabled.");
            yield break;
        }

        // STEP 4: PLAY AUDIO

        audioSource.clip = generatedAudio;
        audioSource.loop = false;

        SetState(VoiceState.Speaking);

        audioSource.Play();

        Debug.Log("Noor: Playing answer audio.");

        yield return null;

        while (audioSource.isPlaying)
        {
            yield return null;
        }

        ReleaseAudio();

        hasCompletedAnswer = true;
        processRoutine = null;

        SetState(VoiceState.Ready);

        Debug.Log("Noor: Interaction completed.");
    }

    // UI STATES
    public void SetState(VoiceState state)
    {
        currentState = state;

        UpdateStopButton();

        if (waveform != null)
            waveform.StopWaveform();

        if (voiceButton != null)
            voiceButton.interactable = true;

        if (askAgainButton != null)
            askAgainButton.gameObject.SetActive(false);

        WriteText(microphoneStatus, Local(
            "Microphone is off",
            "الميكروفون مغلق"));

        switch (state)
        {
            case VoiceState.Ready:

                if (stateIcon != null)
                    stateIcon.sprite = microphoneIcon;

                WriteText(statusText, Local(
                    "Tap to speak",
                    "اضغط للتحدث"));

                WriteText(instructionText, Local(
                    "Ask me anything about aluminium.",
                    "اسألني أي شيء عن الألمنيوم."));

                if (askAgainButton != null)
                    askAgainButton.gameObject.SetActive(hasCompletedAnswer);

                break;

            case VoiceState.Listening:

                if (stateIcon != null)
                    stateIcon.sprite = microphoneIcon;

                WriteText(statusText, Local(
                    "Listening...",
                    "أستمع إليك..."));

                WriteText(instructionText, Local(
                    "Speak now. Tap again when finished.",
                    "تحدث الآن، واضغط مرة أخرى عند الانتهاء."));

                WriteText(microphoneStatus, Local(
                    "Microphone is on",
                    "الميكروفون يعمل"));

                if (waveform != null)
                    waveform.StartWaveform();

                break;

            case VoiceState.Thinking:

                if (stateIcon != null)
                    stateIcon.sprite = thinkingIcon;

                WriteText(statusText, Local(
                    "Thinking...",
                    "أفكر..."));

                WriteText(instructionText, Local(
                    "Noor is preparing your answer.",
                    "نور تحضر إجابتك."));

                if (voiceButton != null)
                    voiceButton.interactable = false;

                break;

            case VoiceState.Speaking:

                if (stateIcon != null)
                    stateIcon.sprite = speakerIcon;

                WriteText(statusText, Local(
                    "Speaking...",
                    "أتحدث..."));

                WriteText(instructionText, Local(
                    "Noor is answering your question.",
                    "نور تجيب عن سؤالك."));

                if (voiceButton != null)
                    voiceButton.interactable = false;

                if (waveform != null)
                    waveform.StartWaveform();

                break;

            case VoiceState.Offline:

                if (stateIcon != null)
                    stateIcon.sprite = microphoneIcon;

                WriteText(statusText, Local(
                    "Noor is unavailable",
                    "نور غير متاحة"));

                WriteText(instructionText, Local(
                    "Tap to try again.",
                    "اضغط للمحاولة مرة أخرى."));

                if (askAgainButton != null)
                    askAgainButton.gameObject.SetActive(true);

                break;
        }
    }

    public void OnStopClick()
    {
        switch (currentState)
        {
            case VoiceState.Listening:

                if (Time.realtimeSinceStartup -
                    recordingStartTime >= minimumRecordingTime)
                {
                    FinishRecording();
                }

                break;

            case VoiceState.Thinking:

                ResetNoor();
                break;

            case VoiceState.Speaking:

                CancelInteraction();
                hasCompletedAnswer = true;
                SetState(VoiceState.Ready);
                break;
        }
    }

    private void UpdateStopButton()
    {
        if (stopButton == null)
            return;

        stopButton.gameObject.SetActive(IsBusy);

        switch (currentState)
        {
            case VoiceState.Listening:

                WriteText(stopButtonText, Local(
                    "Stop Listening",
                    "إيقاف الاستماع"));
                break;

            case VoiceState.Thinking:

                WriteText(stopButtonText, Local(
                    "Cancel",
                    "إلغاء"));
                break;

            case VoiceState.Speaking:

                WriteText(stopButtonText, Local(
                    "Stop Speaking",
                    "إيقاف التحدث"));
                break;
        }
    }

    // ERROR HANDLING
    private void ShowError(string error)
    {
        Debug.LogWarning("Noor Error: " + error);

        CancelInteraction();

        SetState(VoiceState.Offline);

        string title;
        string description;

        string message = (error ?? "").ToLowerInvariant();

        // NO INTERNET
        if (message.Contains("internet") ||
            message.Contains("cannot resolve") ||
            message.Contains("cannot connect") ||
            message.Contains("connection"))
        {
            title = Local(
                "Noor is sleeping",
                "نور نائمة");

            description = Local(
                "No internet connection. Please try again.",
                "لا يوجد اتصال بالإنترنت. يرجى المحاولة مرة أخرى.");
        }

        // API LIMIT
        else if (message.Contains("429") ||
                 message.Contains("quota") ||
                 message.Contains("rate_limit"))
        {
            title = Local(
                "Noor is busy",
                "نور مشغولة");

            description = Local(
                "Too many requests. Please try again later.",
                "طلبات كثيرة. يرجى المحاولة لاحقاً.");
        }

        // MODEL NOT AVAILABLE
        else if (message.Contains("model_not_found") || message.Contains("404"))
        {
            title = Local("Noor is unavailable", "نور غير متاحة");
            description = Local(
                "The AI service is temporarily unavailable.",
                "خدمة الذكاء الاصطناعي غير متاحة مؤقتاً.");
        }

        // API KEY ERROR
        else if (message.Contains("401") ||
                 message.Contains("403") ||
                 message.Contains("api key"))
        {
            title = Local(
                "Noor is unavailable",
                "نور غير متاحة");

            description = Local(
                "The AI service is temporarily unavailable.",
                "خدمة الذكاء الاصطناعي غير متاحة مؤقتاً.");
        }

        // MICROPHONE ERROR
        else if (message.Contains("microphone"))
        {
            title = Local(
                "Microphone unavailable",
                "الميكروفون غير متاح");

            description = Local(
                "Please check the microphone and try again.",
                "يرجى التحقق من الميكروفون والمحاولة مرة أخرى.");
        }

        // NO SPEECH
        else if (message.Contains("no speech") ||
                 message.Contains("no audio") ||
                 message.Contains("empty audio"))
        {
            title = Local(
                "I couldn't hear you",
                "لم أتمكن من سماعك");

            description = Local(
                "Please speak clearly and try again.",
                "يرجى التحدث بوضوح والمحاولة مرة أخرى.");
        }

        // TIMEOUT
        else if (message.Contains("timeout") ||
                 message.Contains("timed out"))
        {
            title = Local(
                "Noor needs a moment",
                "نور تحتاج إلى لحظة");

            description = Local(
                "The request took too long. Please try again.",
                "استغرق الطلب وقتاً طويلاً. يرجى المحاولة مرة أخرى.");
        }

        // VOICE ERROR
        else if (message.Contains("tts") ||
                 message.Contains("voice") ||
                 message.Contains("speech language"))
        {
            title = Local(
                "Voice unavailable",
                "الصوت غير متاح");

            description = Local(
                "You can still read Noor's answer on the screen.",
                "لا يزال بإمكانك قراءة إجابة نور على الشاشة.");
        }

        // OTHER ERRORS
        else
        {
            title = Local(
                "Something went wrong",
                "حدث خطأ ما");

            description = Local(
                "Please try again or return to the main menu.",
                "يرجى المحاولة مرة أخرى أو العودة إلى القائمة الرئيسية.");
        }

        WriteText(errorTitle, title);
        WriteText(errorDescription, description);

        if (errorPanel != null)
            errorPanel.SetActive(true);
    }

    // LANGUAGE
    private string Local(string english, string arabic)
    {
        return IsArabic ? arabic : english;
    }

    // ARABIC AND ENGLISH TEXT
    private void WriteText(TMP_Text target, string value)
    {
        if (target == null)
            return;

        bool rtl = IsArabic &&
                   ArabicShaper.ContainsArabic(value);

        target.textPreprocessor =
            rtl ? arabicPreprocessor : null;

        target.isRightToLeftText = rtl;

        target.enableAutoSizing = false;

        target.text = value;

        target.SetAllDirty();

        target.ForceMeshUpdate(true, true);
    }

    // RELEASE GENERATED AUDIO
    private void ReleaseAudio()
    {
        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.clip = null;
        }

        if (generatedAudio != null)
        {
            Destroy(generatedAudio);
            generatedAudio = null;
        }
    }

    // CANCEL EVERYTHING
    private void CancelInteraction()
    {
        if (openAIService != null)
            openAIService.CancelRequest();

        if (processRoutine != null)
        {
            StopCoroutine(processRoutine);
            processRoutine = null;
        }

        if (microphoneRecorder != null)
            microphoneRecorder.CancelRecording();

        ReleaseAudio();

        if (waveform != null)
            waveform.StopWaveform();
    }

    private void OnDisable()
    {
        CancelInteraction();
    }

    private void OnDestroy()
    {
        if (voiceButton != null)
            voiceButton.onClick.RemoveListener(OnVoiceClick);

        if (askAgainButton != null)
            askAgainButton.onClick.RemoveListener(ResetNoor);

        if (retryButton != null)
            retryButton.onClick.RemoveListener(ResetNoor);
    }
}