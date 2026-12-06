using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class IngotManager : MonoBehaviour
{
    [Serializable]
    public class HotspotEntry
    {
        public string numberLabel = "01";
        public string categoryLabel = "LIGHTWEIGHT";
        public string title;
        [TextArea(2, 5)]
        public string description;
        public Button hotspotButton;
    }

    [Header("3D Ingot & Camera")]
    public Transform ingotPivot;
    public Camera ingotCamera;
    public RawImage ingotRawImage;

    [Header("Rotation & Zoom")]
    public float rotateSpeed = 0.25f;
    public float minPitch = -35f;
    public float maxPitch = 65f;
    public float pinchZoomSpeed = 0.01f;
    public float scrollZoomSpeed = 1.2f;
    public float minDistance = 2.5f;
    public float maxDistance = 8.0f;
    public float defaultYaw = 0f;
    public float defaultPitch = 15f;
    public float defaultDistance = 4.5f;

    [Header("Info Card & Reset")]
    public GameObject hotSpotInfoCard;
    public TextMeshProUGUI hotspotNoText;
    public TextMeshProUGUI hotspotTitleText;
    public TextMeshProUGUI hotspotDescriptionText;
    public Button resetViewButton;
    public List<HotspotEntry> hotspots = new List<HotspotEntry>();

    private float currentYaw;
    private float currentPitch;
    private float currentDistance;
    private int activeHotspotIndex = -1;
    private bool isDraggingPointer;
    private float clearDragTimer;

    void Awake()
    {
        if (ingotCamera == null)
            ingotCamera = Camera.main;

        if (resetViewButton != null)
        {
            resetViewButton.onClick.RemoveAllListeners();
            resetViewButton.onClick.AddListener(ResetView);
        }

        BindHotspotButtons();
        ResetView();
    }

    void BindHotspotButtons()
    {
        for (int i = 0; i < hotspots.Count; i++)
        {
            int index = i;
            if (hotspots[i].hotspotButton != null)
            {
                hotspots[i].hotspotButton.onClick.RemoveAllListeners();
                hotspots[i].hotspotButton.onClick.AddListener(() => SelectHotspot(index));
            }
        }
    }

    public void SelectHotspot(int index)
    {
        if (index < 0 || index >= hotspots.Count)
            return;

        activeHotspotIndex = index;

        HotspotEntry entry = hotspots[index];

        if (hotSpotInfoCard != null)
            hotSpotInfoCard.SetActive(true);

        string label = string.IsNullOrEmpty(entry.categoryLabel)
            ? entry.numberLabel
            : $"{entry.numberLabel} / {entry.categoryLabel}";

        SetHotspotText(hotspotNoText, label);
        SetHotspotText(hotspotTitleText, entry.title);
        SetHotspotText(hotspotDescriptionText, entry.description);
    }

    private class HotspotArabicPreprocessor : ITextPreprocessor
    {
        public string PreprocessText(string text)
        {
            return ArabicShaper.ForRightToLeftTMP(text);
        }
    }

    private readonly HotspotArabicPreprocessor hotspotPreprocessor =
        new HotspotArabicPreprocessor();

    private void SetHotspotText(TMP_Text target, string value)
    {
        if (target == null)
            return;

        value = value ?? string.Empty;

        bool isArabic = ArabicShaper.ContainsArabic(value);

        target.textPreprocessor = isArabic
            ? hotspotPreprocessor
            : null;

        target.isRightToLeftText = isArabic;
        target.enableAutoSizing = false;

        target.text = value;

        target.SetAllDirty();
        target.ForceMeshUpdate(true, true);
    }

    //public void CloseInfoCard()
    //{
    //    activeHotspotIndex = -1;
    //    if (hotSpotInfoCard != null)
    //        hotSpotInfoCard.SetActive(false);
    //}



    public void ResetView()
    {
        currentYaw = defaultYaw;
        currentPitch = defaultPitch;
        currentDistance = Mathf.Clamp(defaultDistance, minDistance, maxDistance);
        isDraggingPointer = false;
        
        ApplyTransform();

        SelectHotspot(0);
    }

    public void ApplyLocalizedHotspots(List<HotspotEntry> localizedList)
    {
        if (localizedList == null) return;

        for (int i = 0; i < localizedList.Count && i < hotspots.Count; i++)
        {
            if (localizedList[i].hotspotButton == null)
                localizedList[i].hotspotButton = hotspots[i].hotspotButton;
        }

        hotspots = localizedList;
        BindHotspotButtons();

        if (activeHotspotIndex >= 0 && activeHotspotIndex < hotspots.Count)
            SelectHotspot(activeHotspotIndex);
        else if(hotspots.Count > 0)
        {
            SelectHotspot(0);
        }
    }

    void Update()
    {
        if (ingotPivot == null || ingotCamera == null) return;

        if (clearDragTimer > 0f)
        {
            clearDragTimer -= Time.unscaledDeltaTime;
            if (clearDragTimer <= 0f)
                isDraggingPointer = false;
        }

        if (Input.touchCount >= 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            if (IsTouchInsideRawImage(t0.position) || IsTouchInsideRawImage(t1.position))
            {
                float prevDist = Vector2.Distance(t0.position - t0.deltaPosition, t1.position - t1.deltaPosition);
                float currDist = Vector2.Distance(t0.position, t1.position);
                currentDistance = Mathf.Clamp(
                    currentDistance - (currDist - prevDist) * pinchZoomSpeed,
                    minDistance,
                    maxDistance
                );
                isDraggingPointer = true;
                clearDragTimer = 0.08f;
                ApplyTransform();
            }
        }
    }

    public void HandleBeginDrag()
    {
        if (Input.touchCount >= 2) return;
        isDraggingPointer = true;
        clearDragTimer = 0f;
    }

    public void HandleDrag(Vector2 delta)
    {
        if (Input.touchCount >= 2 || ingotPivot == null) return;

        currentYaw -= delta.x * rotateSpeed;
        currentPitch = Mathf.Clamp(currentPitch + delta.y * rotateSpeed, minPitch, maxPitch);
        ApplyTransform();
    }

    public void HandleEndDrag()
    {
        clearDragTimer = 0.06f;
    }

    public void HandleViewportClick()
    {
        if (!isDraggingPointer && activeHotspotIndex >= 0)
        {
            //CloseInfoCard();
        }
        isDraggingPointer = false;
    }

    public void HandleScroll(float scrollY)
    {
        if (Mathf.Abs(scrollY) > 0.001f)
        {
            currentDistance = Mathf.Clamp(
                currentDistance - scrollY * scrollZoomSpeed,
                minDistance,
                maxDistance
            );
            ApplyTransform();
        }
    }

    bool IsTouchInsideRawImage(Vector2 screenPos)
    {
        if (ingotRawImage == null) return false;
        Camera uiCam = ingotRawImage.canvas != null && ingotRawImage.canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? ingotRawImage.canvas.worldCamera
            : null;
        return RectTransformUtility.RectangleContainsScreenPoint(ingotRawImage.rectTransform, screenPos, uiCam);
    }

    void ApplyTransform()
    {
        if (ingotPivot == null || ingotCamera == null) return;

        ingotPivot.rotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
        Vector3 offset = ingotCamera.transform.rotation * new Vector3(0f, 0f, -currentDistance);
        ingotCamera.transform.position = ingotPivot.position + offset;
        ingotCamera.transform.LookAt(ingotPivot.position);
    }
}