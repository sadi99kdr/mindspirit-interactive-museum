using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class SwipeController : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Page Settings")]
    public RectTransform cardsContentRect;
    public int maxPage = 3;
    public float pageStepX = 1784f;
    public float minSwipeDistance = 50f;
    public float tweenTime = 0.35f;

    [Header("Pagination")]
    public List<Image> dots = new List<Image>();
    public Color activeColor = Color.white;
    public Color inactiveColor = Color.gray;

    [Header("Navigation Buttons")]
    public Button nextButton;
    public Button previousButton;

    private int currentPage = 0;
    private Vector2 startPosition;
    private Vector2 dragStartPosition;
    private bool rightToLeft;
    private Coroutine animationRoutine;

    private bool positionCaptured;
    private void Awake()
    {
        CaptureStartPosition();
    }

    public void CaptureStartPosition()
    {
        if (positionCaptured || cardsContentRect == null)
            return;

        startPosition = cardsContentRect.anchoredPosition;
        positionCaptured = true;
    }

    private void OnEnable()
    {
        ResetToFirstPage();
        StartCoroutine(ResetAfterLayout());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        animationRoutine = null;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragStartPosition = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        float swipe = eventData.position.x
                      - dragStartPosition.x;

        if (Mathf.Abs(swipe) < minSwipeDistance)
            return;

        if (rightToLeft)
            swipe = -swipe;

        if (swipe < 0)
            NextPage();
        else
            PreviousPage();
    }

    public void NextPage()
    {
        if (currentPage >= maxPage - 1)
            return;

        currentPage++;
        MovePage();
    }

    public void PreviousPage()
    {
        if (currentPage <= 0)
            return;

        currentPage--;
        MovePage();
    }

    private void MovePage()
    {
        float direction = rightToLeft ? 1f : -1f;

        Vector2 target = startPosition;

        if (rightToLeft)
            target.x = -startPosition.x;

        target.x += currentPage
                    * Mathf.Abs(pageStepX)
                    * direction;

        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        animationRoutine = StartCoroutine(
            AnimatePage(target));

        UpdateDots();
    }

    private IEnumerator AnimatePage(Vector2 target)
    {
        Vector2 start = cardsContentRect.anchoredPosition;
        float elapsed = 0f;

        while (elapsed < tweenTime)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / tweenTime);

            t = Mathf.SmoothStep(0f, 1f, t);

            cardsContentRect.anchoredPosition =
                Vector2.Lerp(start, target, t);

            yield return null;
        }

        cardsContentRect.anchoredPosition = target;
        animationRoutine = null;
    }
    private IEnumerator ResetAfterLayout()
    {
        yield return null;

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            cardsContentRect);

        Canvas.ForceUpdateCanvases();

        ResetToFirstPage();
    }

    public void ResetToFirstPage()
    {
        StopAllCoroutines();
        animationRoutine = null;

        currentPage = 0;

        Vector2 target = startPosition;

        if (rightToLeft)
            target.x = -startPosition.x;

        cardsContentRect.anchoredPosition = target;

        UpdateDots();
    }

    public void SetRightToLeft(bool value)
    {
        StopAllCoroutines();
        animationRoutine = null;

        rightToLeft = value;
        currentPage = 0;

        ResetToFirstPage();

        if (isActiveAndEnabled)
            StartCoroutine(ResetAfterLayout());
    }

    private void UpdateDots()
    {
        for (int i = 0; i < dots.Count; i++)
        {
            if (dots[i] != null)
            {
                dots[i].color = i == currentPage
                    ? activeColor
                    : inactiveColor;
            }
        }

        if (nextButton != null)
            nextButton.interactable = currentPage < maxPage - 1;

        if (previousButton != null)
            previousButton.interactable = currentPage > 0;
    }
}