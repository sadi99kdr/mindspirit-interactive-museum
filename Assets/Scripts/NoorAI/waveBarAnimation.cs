using UnityEngine;
using UnityEngine.UI;

public class waveBarAnimation : MonoBehaviour
{
    [Header("Waveform Settings")]
    public int barCount = 15;
    public float barWidth = 6f;
    public float spacing = 12f;
    public float minHeight = 5f;
    public float maxHeight = 60f;
    public float speed = 5f;

    public Color barColor =
        new Color32(212, 237, 153, 255);

    private bool isAnimating;
    private RectTransform[] bars;

    private void Awake()
    {
        bars = new RectTransform[barCount];

        for (int i = 0; i < barCount; i++)
        {
            GameObject bar = new GameObject(
                "Bar " + (i + 1),
                typeof(RectTransform),
                typeof(Image));

            bar.transform.SetParent(transform, false);

            RectTransform rect =
                bar.GetComponent<RectTransform>();

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            rect.sizeDelta =
                new Vector2(barWidth, minHeight);

            rect.anchoredPosition = new Vector2(
                (i - (barCount - 1) / 2f) * spacing,
                0);

            Image image = bar.GetComponent<Image>();

            image.color = barColor;
            image.raycastTarget = false;

            bars[i] = rect;
        }
    }

    private void Update()
    {
        if (bars == null)
            return;

        for (int i = 0; i < bars.Length; i++)
        {
            float height = minHeight;

            if (isAnimating)
            {
                height = minHeight +
                    Mathf.Abs(Mathf.Sin(
                        Time.unscaledTime * speed +
                        i * 0.6f))
                    * (maxHeight - minHeight);
            }

            bars[i].sizeDelta =
                new Vector2(barWidth, height);
        }
    }

    public void StartWaveform()
    {
        isAnimating = true;
    }

    public void StopWaveform()
    {
        isAnimating = false;
    }

    private void OnDisable()
    {
        StopWaveform();
    }
}