using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class DraggableFood : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public bool isHealthy;
    [HideInInspector] public KitchenGameManager gameManager;
    [HideInInspector] public RectTransform mouthDropZone;
    public float dropPadding = 30f;

    private RectTransform rectTransform;
    private Canvas parentCanvas;
    private CanvasGroup canvasGroup;
    private Vector2 originalAnchoredPosition;
    private Image foodImage;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        foodImage = GetComponent<Image>();
        parentCanvas = GetComponentInParent<Canvas>();
        originalAnchoredPosition = rectTransform.anchoredPosition;
    }

    public void SetupFood(Sprite foodSprite, bool healthyStatus)
    {
        isHealthy = healthyStatus;
        if (foodImage != null)
        {
            foodImage.sprite = foodSprite;
            foodImage.preserveAspect = true;
        }
        ResetPosition();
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
        if (gameManager == null)
            gameManager = FindFirstObjectByType<KitchenGameManager>();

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

        if (gameManager == null)
            gameManager = FindFirstObjectByType<KitchenGameManager>();

        if (mouthDropZone == null && gameManager != null)
            mouthDropZone = gameManager.mouthDropZone;

        Camera cam = eventData.pressEventCamera;
        if (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay && cam == null)
        {
            cam = parentCanvas.worldCamera != null ? parentCanvas.worldCamera : Camera.main;
        }

        bool droppedInMouth = IsPointNearMouth(eventData.position, cam);

        ResetPosition();

        if (droppedInMouth && gameManager != null && !gameManager.IsGameFinished())
        {
            gameManager.OnFoodDropped(isHealthy);
        }
        else
        {
            SoundManager.Play("drop");
        }
    }

    private bool IsPointNearMouth(Vector2 screenPoint, Camera cam)
    {
        if (mouthDropZone == null) return false;

        if (RectTransformUtility.RectangleContainsScreenPoint(mouthDropZone, screenPoint, cam))
            return true;

        Vector3[] corners = new Vector3[4];
        mouthDropZone.GetWorldCorners(corners);

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;

        for (int i = 0; i < 4; i++)
        {
            Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, corners[i]);
            if (sp.x < minX) minX = sp.x;
            if (sp.x > maxX) maxX = sp.x;
            if (sp.y < minY) minY = sp.y;
            if (sp.y > maxY) maxY = sp.y;
        }

        return screenPoint.x >= (minX - dropPadding) &&
               screenPoint.x <= (maxX + dropPadding) &&
               screenPoint.y >= (minY - dropPadding) &&
               screenPoint.y <= (maxY + dropPadding);
    }
}