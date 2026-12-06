using System;
using System.IO;
using UnityEngine;

// Reads config.json, en.json and ar.json from StreamingAssets (editable without a rebuild).
// Creates itself at startup, so nothing needs to be added to the scene.
// Reads files directly, which suits the Windows kiosk build (not Android or WebGL).
public class KioskConfigAndContentLoader : MonoBehaviour
{
    public static KioskConfigAndContentLoader Instance { get; private set; }

    public KioskConfig Config { get; private set; } = new KioskConfig();
    public event Action OnContentReloaded;

    private KioskContentData english = new KioskContentData();
    private KioskContentData arabic = new KioskContentData();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateAtStartup()
    {
        if (Instance == null)
            new GameObject("Kiosk Content Loader").AddComponent<KioskConfigAndContentLoader>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    private void Start()
    {
        ContentBinder.ApplyAttract(english, arabic);
    }

    public KioskContentData GetContent(bool isArabic) => isArabic ? arabic : english;

    public void Reload()
    {
        Load();
        ContentBinder.ApplyAttract(english, arabic);
        OnContentReloaded?.Invoke();
    }

    // Returns false if the file could not be written; the new value still applies until restart.
    public bool SaveIdleTimeout(int seconds)
    {
        Config.idleTimeoutSeconds = seconds;
        try
        {
            File.WriteAllText(PathFor("config.json"), JsonUtility.ToJson(Config, true));
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Could not save config.json: " + ex.Message);
            return false;
        }
    }

    public static string PathFor(string relative) => Path.Combine(Application.streamingAssetsPath, relative);

    private void Load()
    {
        Config = Read("config.json", new KioskConfig());
        Config.idleTimeoutSeconds = Mathf.Clamp(Config.idleTimeoutSeconds,
            AdminPanel.MinTimeoutSeconds, AdminPanel.MaxTimeoutSeconds);
        english = Read("en.json", new KioskContentData());
        arabic = Read("ar.json", new KioskContentData());
    }

    // A missing or broken file must never stop the kiosk: log it and use the fallback.
    private static T Read<T>(string file, T fallback) where T : class
    {
        try
        {
            T result = JsonUtility.FromJson<T>(File.ReadAllText(PathFor(file)));
            return result ?? fallback;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"Could not load {file}: {ex.Message}");
            return fallback;
        }
    }
}
