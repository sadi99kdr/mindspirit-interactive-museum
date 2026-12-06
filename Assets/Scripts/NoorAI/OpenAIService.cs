using System;
using System.IO;
using System.Text;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class OpenAIService : MonoBehaviour
{
    [Serializable]
    public class APIConfig
    {
        public string groqApiKey;

        public string chatModel =
            "llama-3.3-70b-versatile";

        public string transcriptionModel =
            "whisper-large-v3-turbo";

        public string englishVoice = "en-US";
        public string arabicVoice = "ar-SA";
        public int speechRate = 0;
        public int speechVolume = 100;
    }

    [Serializable]
    private class TranscriptionResponse
    {
        public string text;
    }

    [Serializable]
    private class Message
    {
        public string role;
        public string content;
    }

    [Serializable]
    private class ChatRequest
    {
        public string model;
        public Message[] messages;
        public int max_tokens = 250;
        public float temperature = 0.4f;
    }

    [Serializable]
    private class Choice
    {
        public Message message;
    }

    [Serializable]
    private class ChatResponse
    {
        public Choice[] choices;
    }
    [Header("Text To Speech")]
    public WindowsTTS windowsTTS;

    [Header("API Settings")]
    public int requestTimeout = 30;

    private APIConfig config;

    private UnityWebRequest activeRequest;

    private const string BaseURL =
        "https://api.groq.com/openai/v1/";

    public bool IsConfigured =>
        config != null &&
        !string.IsNullOrWhiteSpace(config.groqApiKey) &&
        config.groqApiKey != "YOUR_GROQ_API_KEY";

    private void Awake()
    {
        LoadConfig();
    }

    // LOAD CONFIGURATION
    public void LoadConfig()
    {
        config = null;

        string path = Path.Combine(Application.streamingAssetsPath, "groq.json");

        if (!File.Exists(path))
        {
            Debug.LogWarning("groq.json not found.");
            return;
        }

        try
        {
            config = JsonUtility.FromJson<APIConfig>(
                File.ReadAllText(path));

            if (!IsConfigured)
            {
                Debug.LogWarning("Groq API key missing.");
                return;
            }

            config.groqApiKey =
                config.groqApiKey.Trim();

            Debug.Log("Groq configuration loaded.");
        }
        catch (Exception)
        {
            Debug.LogWarning("Invalid API configuration.");
        }
    }

    // SPEECH TO TEXT
    public IEnumerator SpeechToText(
        byte[] wavData,
        bool isArabic,
        Action<string> onSuccess,
        Action<string> onError)
    {
        if (!IsConfigured)
        {
            onError?.Invoke("Groq API key missing.");
            yield break;
        }

        if (wavData == null || wavData.Length <= 44)
        {
            onError?.Invoke("No recorded audio.");
            yield break;
        }

        WWWForm form = new WWWForm();

        form.AddBinaryData(
            "file",
            wavData,
            "question.wav",
            "audio/wav");

        form.AddField(
            "model",
            config.transcriptionModel);

        form.AddField(
            "language",
            isArabic ? "ar" : "en");

        form.AddField(
            "response_format",
            "json");

        form.AddField(
            "temperature",
            "0");

        using (UnityWebRequest request =
            UnityWebRequest.Post(
                BaseURL + "audio/transcriptions", form))
        {
            PrepareRequest(request);

            Debug.Log("Groq: Transcribing audio.");

            yield return request.SendWebRequest();

            activeRequest = null;

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                onError?.Invoke(GetError(request));
                yield break;
            }

            TranscriptionResponse response = null;

            try
            {
                response =
                    JsonUtility.FromJson<TranscriptionResponse>(
                        request.downloadHandler.text);
            }
            catch (Exception)
            {
                Debug.LogWarning(
                    "Invalid transcription response.");
            }

            if (response == null ||
                string.IsNullOrWhiteSpace(response.text))
            {
                onError?.Invoke("No speech detected.");
                yield break;
            }

            Debug.Log("Groq: Transcription successful.");

            onSuccess?.Invoke(response.text.Trim());
        }
    }

    // GENERATE AI ANSWER
    public IEnumerator GenerateAnswer(
        string question,
        bool isArabic,
        Action<string> onSuccess,
        Action<string> onError)
    {
        if (!IsConfigured)
        {
            onError?.Invoke("Groq API key missing.");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(question))
        {
            onError?.Invoke("Question is empty.");
            yield break;
        }

        string language = isArabic
            ? "Arabic"
            : "English";

        string systemPrompt =
            "You are Noor, a friendly AI museum guide " +
            "for an interactive aluminium exhibition " +
            "in the United Arab Emirates. " +

            "Answer questions about aluminium, " +
            "its properties, recycling, manufacturing, " +
            "DUBAL, EMAL and Emirates Global Aluminium. " +

            "Keep answers accurate, friendly and concise. " +
            "Use a maximum of 60 words. " +
            "Use plain text without markdown. " +
            "If you are unsure, say so. " +

            "Politely redirect unrelated questions " +
            "back to aluminium. " +

            "Always respond in " + language + ".";

        ChatRequest body = new ChatRequest
        {
            model = config.chatModel,

            messages = new Message[]
            {
                new Message
                {
                    role = "system",
                    content = systemPrompt
                },

                new Message
                {
                    role = "user",
                    content = question
                }
            }
        };

        string json = JsonUtility.ToJson(body);

        using (UnityWebRequest request =
            CreateJsonRequest(
                BaseURL + "chat/completions", json))
        {
            request.downloadHandler =
                new DownloadHandlerBuffer();

            PrepareRequest(request);

            Debug.Log("Groq: Generating answer.");

            yield return request.SendWebRequest();

            activeRequest = null;

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                onError?.Invoke(GetError(request));
                yield break;
            }

            ChatResponse response = null;

            try
            {
                response =
                    JsonUtility.FromJson<ChatResponse>(
                        request.downloadHandler.text);
            }
            catch (Exception)
            {
                Debug.LogWarning("Invalid AI response.");
            }

            if (response == null ||
                response.choices == null ||
                response.choices.Length == 0 ||
                response.choices[0].message == null ||
                string.IsNullOrWhiteSpace(
                    response.choices[0].message.content))
            {
                onError?.Invoke("Empty AI response.");
                yield break;
            }

            Debug.Log("Groq: Answer generated.");

            onSuccess?.Invoke(
                response.choices[0].message.content.Trim());
        }
    }

    // TEMPORARY TEXT TO SPEECH
    // Windows TTS will be connected next.
    public IEnumerator TextToSpeech(
    string text,
    Action<AudioClip> onSuccess,
    Action<string> onError)
    {
        if (windowsTTS == null)
        {
            onError?.Invoke("Windows TTS is not assigned.");
            yield break;
        }

        bool isArabic =
            LanguageToggle.Instance != null &&
            LanguageToggle.Instance.IsArabic;

        windowsTTS.englishVoice = config.englishVoice;
        windowsTTS.arabicVoice = config.arabicVoice;
        windowsTTS.speechRate = config.speechRate;
        windowsTTS.speechVolume = config.speechVolume;

        yield return windowsTTS.GenerateSpeech(
            text,
            isArabic,
            onSuccess,
            onError
        );
    }
    // CREATE JSON REQUEST
    private UnityWebRequest CreateJsonRequest(
        string url,
        string json)
    {
        UnityWebRequest request =
            new UnityWebRequest(url, "POST");

        request.uploadHandler =
            new UploadHandlerRaw(
                Encoding.UTF8.GetBytes(json));

        request.SetRequestHeader(
            "Content-Type",
            "application/json");

        return request;
    }

    // API AUTHORIZATION
    private void PrepareRequest(
        UnityWebRequest request)
    {
        request.SetRequestHeader(
            "Authorization",
            "Bearer " + config.groqApiKey);

        request.timeout = requestTimeout;

        activeRequest = request;
    }

    // DETAILED ERROR HANDLING
    private string GetError(
        UnityWebRequest request)
    {
        string response =
            request.downloadHandler != null
            ? request.downloadHandler.text
            : "";

        string error =
            "Groq API Error: " +
            request.responseCode +
            "\nMessage: " +
            request.error +
            "\nResponse: " +
            response;

        Debug.LogWarning(error);

        return error;
    }

    // CANCEL REQUEST
    public void CancelRequest()
    {
        if (activeRequest != null)
        {
            activeRequest.Abort();
            activeRequest = null;
        }

        if (windowsTTS != null)
        {
            windowsTTS.CancelSpeech();
        }
    }

    private void OnDisable()
    {
        CancelRequest();
    }
}