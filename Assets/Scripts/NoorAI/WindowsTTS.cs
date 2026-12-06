using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Networking;

public class WindowsTTS : MonoBehaviour
{
    [Header("Voice Settings")]
    public string englishVoice = "en-US";
    public string arabicVoice = "ar-SA";

    [Range(-10, 10)]
    public int speechRate = 0;

    [Range(0, 100)]
    public int speechVolume = 100;

    public float timeout = 30f;

    private Process activeProcess;
    private string activeFile;
    private UnityWebRequest activeRequest;

    public IEnumerator GenerateSpeech(
        string text,
        bool isArabic,
        Action<AudioClip> onSuccess,
        Action<string> onError)
    {
        CancelSpeech();

        if (string.IsNullOrWhiteSpace(text))
        {
            onError?.Invoke("Speech text is empty.");
            yield break;
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN

        string culture = isArabic
            ? arabicVoice
            : englishVoice;

        string filePath = Path.Combine(
            Application.temporaryCachePath,
            "Noor_" + Guid.NewGuid() + ".wav");

        activeFile = filePath;

        string encodedText = Convert.ToBase64String(
            Encoding.UTF8.GetBytes(text));

        string safePath = filePath.Replace("'", "''");
        string safeCulture = culture.Replace("'", "''");

        string command =
            "$ErrorActionPreference = 'Stop';" +

            "Add-Type -AssemblyName System.Speech;" +

            "$speaker = New-Object " +
            "System.Speech.Synthesis.SpeechSynthesizer;" +

            "try {" +

            "$culture = " +
            "[System.Globalization.CultureInfo]" +
            "::GetCultureInfo('" + safeCulture + "');" +

            "$speaker.SelectVoiceByHints(" +
            "[System.Speech.Synthesis.VoiceGender]::NotSet," +
            "[System.Speech.Synthesis.VoiceAge]::NotSet," +
            "0,$culture);" +

            "if ($speaker.Voice.Culture.TwoLetterISOLanguageName " +
            "-ne $culture.TwoLetterISOLanguageName) {" +
            "throw 'Required speech language is not installed';" +
            "};" +

            "$speaker.Rate = " +
            Mathf.Clamp(speechRate, -10, 10) + ";" +

            "$speaker.Volume = " +
            Mathf.Clamp(speechVolume, 0, 100) + ";" +

            "$text = [System.Text.Encoding]::UTF8.GetString(" +
            "[System.Convert]::FromBase64String('" +
            encodedText + "'));" +

            "$speaker.SetOutputToWaveFile('" +
            safePath + "');" +

            "$speaker.Speak($text);" +

            "} finally { $speaker.Dispose(); }";

        string encodedCommand =
            Convert.ToBase64String(
                Encoding.Unicode.GetBytes(command));

        string startError = null;

        try
        {
            ProcessStartInfo info =
                new ProcessStartInfo();

            info.FileName = Path.Combine(
                Environment.SystemDirectory,
                @"WindowsPowerShell\v1.0\powershell.exe");

            info.Arguments =
                "-NoProfile -NonInteractive " +
                "-EncodedCommand " + encodedCommand;

            info.UseShellExecute = false;
            info.CreateNoWindow = true;

            activeProcess = Process.Start(info);

            if (activeProcess == null)
                startError = "PowerShell could not start.";
        }
        catch (Exception e)
        {
            startError = e.Message;
        }

        if (startError != null)
        {
            CancelSpeech();
            onError?.Invoke(startError);
            yield break;
        }

        UnityEngine.Debug.Log(
            "Windows TTS: Generating " + culture + " voice.");

        float startTime = Time.realtimeSinceStartup;

        while (activeProcess != null &&
               !activeProcess.HasExited)
        {
            if (Time.realtimeSinceStartup -
                startTime >= timeout)
            {
                CancelSpeech();

                onError?.Invoke(
                    "Windows TTS timed out.");

                yield break;
            }

            yield return null;
        }

        if (activeProcess == null)
            yield break;

        int exitCode = activeProcess.ExitCode;

        activeProcess.Dispose();
        activeProcess = null;

        if (exitCode != 0 || !File.Exists(filePath))
        {
            CancelSpeech();

            onError?.Invoke(
                "Voice generation failed. " +
                "Check installed Windows speech voices.");

            yield break;
        }

        string url = new Uri(filePath).AbsoluteUri;

        using (UnityWebRequest request =
            UnityWebRequestMultimedia.GetAudioClip(
                url, AudioType.WAV))
        {
            activeRequest = request;
            request.timeout = 10;

            yield return request.SendWebRequest();

            activeRequest = null;

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                string error = request.error;

                DeleteAudioFile();

                onError?.Invoke(error);

                yield break;
            }

            AudioClip clip =
                DownloadHandlerAudioClip.GetContent(request);

            DeleteAudioFile();

            if (clip == null || clip.samples == 0)
            {
                onError?.Invoke(
                    "Generated audio is empty.");

                yield break;
            }

            UnityEngine.Debug.Log(
                "Windows TTS: Audio generated successfully.");

            onSuccess?.Invoke(clip);
        }

#else

        onError?.Invoke(
            "Windows TTS requires Windows.");

        yield break;

#endif
    }

    public void CancelSpeech()
    {
        if (activeRequest != null)
        {
            activeRequest.Abort();
            activeRequest = null;
        }

        if (activeProcess != null)
        {
            try
            {
                if (!activeProcess.HasExited)
                    activeProcess.Kill();
            }
            catch (Exception)
            {
                // Process may have already exited.
            }

            activeProcess.Dispose();
            activeProcess = null;
        }

        DeleteAudioFile();
    }

    private void DeleteAudioFile()
    {
        if (string.IsNullOrEmpty(activeFile))
            return;

        try
        {
            if (File.Exists(activeFile))
                File.Delete(activeFile);
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning(e.Message);
        }

        activeFile = null;
    }

    private void OnDisable()
    {
        CancelSpeech();
    }
}