using UnityEngine;
using System.IO;
using System.Text;

public static class WavUtility
{
    public static byte[] FromAudioClip(
        AudioClip clip, int sampleFrames)
    {
        if (clip == null || sampleFrames <= 0)
            return null;

        sampleFrames = Mathf.Min(
            sampleFrames, clip.samples);

        int channels = clip.channels;
        int frequency = clip.frequency;

        float[] samples =
            new float[sampleFrames * channels];

        if (!clip.GetData(samples, 0))
            return null;

        int dataSize = samples.Length * 2;

        using (MemoryStream stream = new MemoryStream())
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataSize);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));

            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels);
            writer.Write(frequency);
            writer.Write(frequency * channels * 2);
            writer.Write((short)(channels * 2));
            writer.Write((short)16);

            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            foreach (float sample in samples)
            {
                short value = (short)(
                    Mathf.Clamp(sample, -1f, 1f) * 32767f);

                writer.Write(value);
            }

            writer.Flush();

            return stream.ToArray();
        }
    }
}