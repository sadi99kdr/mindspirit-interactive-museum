using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class IngotRawImage : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IScrollHandler
{

    public IngotManager controller;

    public void OnBeginDrag(PointerEventData eventData)
    {
        controller?.HandleBeginDrag();
    }

    public void OnDrag(PointerEventData eventData)
    {
        controller?.HandleDrag(eventData.delta);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        controller?.HandleEndDrag();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        controller?.HandleViewportClick();
    }

    public void OnScroll(PointerEventData eventData)
    {
        controller?.HandleScroll(eventData.scrollDelta.y);
    }

}

