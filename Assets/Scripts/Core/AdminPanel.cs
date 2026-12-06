using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
public class AdminPanel : MonoBehaviour
{
    public const int MinTimeoutSeconds = 10;
    public const int MaxTimeoutSeconds = 360;
    [Header("Visitor Session")]
    public TMP_InputField timeoutInput;
    public Button minusBtn, plusBtn, saveBtn, exitBtn;

    [Header("System Status")]
    public TMP_Text versionText;
    public TMP_Text fpsText;
    public TMP_Text internetText;
    public float fpsRefreshInterval = 0.75f;

    [Header("StreamingAssets JSON Status")]
    public string[] jsonFiles = { "config.json", "ar.json", "en.json" };
    public TMP_Text jsonStatusText;

    public event System.Action<int> OnTimeoutSaved;

    private int timeout = 75;
    private float fpsTimer;
    private int frameCount;
    
    private void Start()
    {
        

        timeout = ConfiguredTimeout();

        if (timeoutInput != null)
            timeoutInput.text = timeout.ToString();

        if (versionText != null)
            versionText.text = Application.version;

        if (minusBtn != null)
            minusBtn.onClick.AddListener(() => ChangeTimeout(-10));

        if (plusBtn != null)
            plusBtn.onClick.AddListener(() => ChangeTimeout(10));

        if (saveBtn != null)
            saveBtn.onClick.AddListener(SaveTimeout);

        if (exitBtn != null)
            exitBtn.onClick.AddListener(ExitApp);

        StartCoroutine(RefreshStreamingAssetsJson());
    }

    private void OnEnable()
    {
        timeout = ConfiguredTimeout();

        if (timeoutInput != null)
            timeoutInput.text = timeout.ToString();

        fpsTimer = 0f;
        frameCount = 0;
        StartCoroutine(RefreshStreamingAssetsJson());
    }

    private int ConfiguredTimeout()
    {
        var loader = KioskConfigAndContentLoader.Instance;
        return loader != null ? loader.Config.idleTimeoutSeconds : timeout;
    }

    private void Update()
    {
        UpdateFpsDisplay();

        if (internetText != null)
        {
            bool online = Application.internetReachability != NetworkReachability.NotReachable;
            internetText.text = online ? "• Online" : "• Offline";
        }
    }

    private void UpdateFpsDisplay()
    {
        fpsTimer += Time.unscaledDeltaTime;
        frameCount++;

        if (fpsTimer >= fpsRefreshInterval)
        {
            if (fpsText != null)
            {
                int avgFps = Mathf.RoundToInt(frameCount / fpsTimer);
                fpsText.text = avgFps + " FPS";
            }

            fpsTimer = 0f;
            frameCount = 0;
        }
    }

    public IEnumerator RefreshStreamingAssetsJson()
    {
        if (jsonStatusText == null) yield break;

        List<string> issues = new List<string>();

        foreach (string fileName in jsonFiles)
        {
            if (string.IsNullOrWhiteSpace(fileName)) continue;

            yield return ValidateSingleFile(fileName.Trim(), issues);
        }

        if (issues.Count == 0)
        {
            jsonStatusText.text = "• OK";
        }
        else
        {
            jsonStatusText.text = string.Join("\n", issues);
        }
    }

    private IEnumerator ValidateSingleFile(string fileName, List<string> issues)
    {
        string path = Path.Combine(Application.streamingAssetsPath, fileName);

        if (path.Contains("://") || path.StartsWith("jar:"))
        {
            using (UnityWebRequest req = UnityWebRequest.Get(path))
            {
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    string reason = req.responseCode == 404 ? "Missing" : $"Read error ({req.error})";
                    issues.Add($"{fileName}: {reason}");
                    yield break;
                }

                CheckJsonContent(fileName, req.downloadHandler.text, issues);
            }
        }
        else
        {
            if (!File.Exists(path))
            {
                issues.Add($"{fileName}: Missing");
                yield break;
            }

            try
            {
                string json = File.ReadAllText(path);
                CheckJsonContent(fileName, json, issues);
            }
            catch (System.Exception ex)
            {
                issues.Add($"{fileName}: {ex.Message}");
            }
        }
    }

    private void CheckJsonContent(string fileName, string rawJson, List<string> issues)
    {
        string json = (rawJson ?? string.Empty).Trim();

        if (string.IsNullOrEmpty(json))
        {
            issues.Add($"{fileName}: Empty");
            return;
        }

        if (!IsValidJson(json))
        {
            issues.Add($"{fileName}: Invalid JSON");
        }
    }

    private bool IsValidJson(string json)
    {
        if (!(json.StartsWith("{") && json.EndsWith("}")) &&
            !(json.StartsWith("[") && json.EndsWith("]")))
            return false;

        Stack<char> stack = new Stack<char>();
        bool inString = false, escaped = false;

        foreach (char c in json)
        {
            if (escaped) { escaped = false; continue; }
            if (c == '\\' && inString) { escaped = true; continue; }
            if (c == '"') { inString = !inString; continue; }
            if (inString) continue;

            if (c == '{' || c == '[') stack.Push(c);
            else if (c == '}' || c == ']')
            {
                if (stack.Count == 0) return false;
                char open = stack.Pop();
                if ((c == '}' && open != '{') || (c == ']' && open != '[')) return false;
            }
        }

        return !inString && stack.Count == 0;
    }

    private void ChangeTimeout(int amount)
    {
        timeout = Mathf.Clamp(timeout + amount, MinTimeoutSeconds, MaxTimeoutSeconds);
        if (timeoutInput != null)
            timeoutInput.text = timeout.ToString();
    }

    private void SaveTimeout()
    {
        if (timeoutInput != null && int.TryParse(timeoutInput.text, out int val))
            timeout = Mathf.Clamp(val, MinTimeoutSeconds, MaxTimeoutSeconds);
        else
            timeout = Mathf.Clamp(timeout, MinTimeoutSeconds, MaxTimeoutSeconds);

        if (timeoutInput != null)
            timeoutInput.text = timeout.ToString();

        if (KioskConfigAndContentLoader.Instance != null)
            KioskConfigAndContentLoader.Instance.SaveIdleTimeout(timeout);
        OnTimeoutSaved?.Invoke(timeout);
    }

    private void ExitApp()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}