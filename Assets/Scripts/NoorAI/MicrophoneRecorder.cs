using UnityEngine;
public class MicrophoneRecorder : MonoBehaviour
{
    [Header("Recording Settings")]
    public int maxRecordingSeconds = 15;
    public int sampleRate = 16000;

    private AudioClip recordedClip;
    private string microphoneDevice;
    private float recordingStartTime;

    public bool IsRecording { get; private set; }

    private void Start()
    {
        foreach (string device in Microphone.devices)
        {
            Debug.Log("Available Microphone: " + device);
        }
    }
    public bool StartRecording()
    {
        if (IsRecording)
            return false;

        if (Microphone.devices.Length == 0)
        {
            Debug.LogWarning("No microphone detected.");
            return false;
        }

        microphoneDevice = Microphone.devices[0];

        recordedClip = Microphone.Start(
            microphoneDevice,
            false,
            maxRecordingSeconds,
            sampleRate
        );

        IsRecording = recordedClip != null;
        recordingStartTime = Time.realtimeSinceStartup;

        if (IsRecording)
            Debug.Log("Microphone recording started.");

        return IsRecording;
    }

    public byte[] StopRecording()
    {
        if (!IsRecording || recordedClip == null)
            return null;

        int position = Microphone.GetPosition(
            microphoneDevice);

        // Handle maximum recording duration.
        if (!Microphone.IsRecording(microphoneDevice) &&
            Time.realtimeSinceStartup - recordingStartTime
            >= maxRecordingSeconds)
        {
            position = recordedClip.samples;
        }

        Microphone.End(microphoneDevice);

        IsRecording = false;

        byte[] wavData = null;

        if (position > 0)
        {
            wavData = WavUtility.FromAudioClip(
                recordedClip, position);
        }

        Destroy(recordedClip);
        recordedClip = null;

        Debug.Log("Microphone recording stopped.");

        return wavData;
    }

    public void CancelRecording()
    {
        if (IsRecording)
        {
            Microphone.End(microphoneDevice);
        }

        IsRecording = false;

        if (recordedClip != null)
        {
            Destroy(recordedClip);
            recordedClip = null;
        }
    }

    private void OnDisable()
    {
        CancelRecording();
    }
}