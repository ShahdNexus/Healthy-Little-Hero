using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class DraggableTrash : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Drop Detection Settings")]
    public float dropPadding = 60f; // زيادة مساحة القبول حول كل سلة بالبكسل

    [HideInInspector] public string currentCategory;
    [HideInInspector] public RecyclingGameManager gameManager;
    [HideInInspector] public List<RecyclingBin> bins;

    private RectTransform rectTransform;
    private Canvas parentCanvas;
    private CanvasGroup canvasGroup;
    private Vector2 originalAnchoredPosition;
    private Image trashImage;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        trashImage = GetComponent<Image>();
        parentCanvas = GetComponentInParent<Canvas>();
        originalAnchoredPosition = rectTransform.anchoredPosition;
    }

    public void SetupTrash(Sprite itemSprite, string category, Vector2? customPosition = null)
    {
        currentCategory = category;

        if (customPosition.HasValue)
        {
            originalAnchoredPosition = customPosition.Value;
        }

        if (trashImage != null)
        {
            trashImage.sprite = itemSprite;
            trashImage.preserveAspect = true;
        }

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
        }

        ResetPosition();
        gameObject.SetActive(true);
    }

    public void ResetPosition()
    {
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = originalAnchoredPosition;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (gameManager != null && gameManager.IsGameFinished()) return;

        canvasGroup.blocksRaycasts = false;
        transform.SetAsLastSibling();

        SoundManager.Play("pickup");
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (gameManager != null && gameManager.IsGameFinished()) return;

        float scaleFactor = (parentCanvas != null) ? parentCanvas.scaleFactor : 1f;
        rectTransform.anchoredPosition += eventData.delta / scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;

        RecyclingBin droppedBin = FindBestBin(eventData);

        if (droppedBin != null && gameManager != null && !gameManager.IsGameFinished())
        {
            bool isCorrect = gameManager.OnTrashDroppedIntoBin(this, currentCategory, droppedBin.binCategory);
            if (!isCorrect)
            {
                ResetPosition();
            }
        }
        else
        {
            ResetPosition();
            SoundManager.Play("drop");
        }
    }

    private RecyclingBin FindBestBin(PointerEventData eventData)
    {
        if (bins == null || bins.Count == 0) return null;

        Camera cam = eventData.pressEventCamera;
        if (cam == null && parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            cam = parentCanvas.worldCamera;
        }

        Vector2 trashScreenPos = RectTransformUtility.WorldToScreenPoint(cam, rectTransform.position);
        RecyclingBin closestBin = null;
        float bestDistance = float.MaxValue;

        foreach (RecyclingBin bin in bins)
        {
            if (bin == null || bin.rectTransform == null || !bin.gameObject.activeInHierarchy) continue;

            bool pointerInside = IsPointInsideExpandedRect(bin.rectTransform, eventData.position, cam, dropPadding);
            bool trashCenterInside = IsPointInsideExpandedRect(bin.rectTransform, trashScreenPos, cam, dropPadding);

            if (pointerInside || trashCenterInside)
            {
                Vector2 binScreenPos = RectTransformUtility.WorldToScreenPoint(cam, bin.rectTransform.position);
                float dist = Vector2.Distance(trashScreenPos, binScreenPos);
                if (dist < bestDistance)
                {
                    bestDistance = dist;
                    closestBin = bin;
                }
            }
        }

        return closestBin;
    }

    private bool IsPointInsideExpandedRect(RectTransform targetRect, Vector2 screenPoint, Camera cam, float padding)
    {
        Rect r = targetRect.rect;
        Rect expanded = new Rect(
            r.xMin - padding,
            r.yMin - padding,
            r.width + padding * 2f,
            r.height + padding * 2f
        );

        return RectTransformUtility.ScreenPointToLocalPointInRectangle(targetRect, screenPoint, cam, out Vector2 localPoint)
               && expanded.Contains(localPoint);
    }
}