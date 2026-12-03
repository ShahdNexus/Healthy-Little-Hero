using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasGroup))]
public class PopUpFeedback : MonoBehaviour
{
    [Header("Animation Settings")]
    public float riseDistance = 200f;
    public float duration = 1.0f;
    public float maxScale = 1.25f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector2 startAnchoredPos;
    private Coroutine playRoutine;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        startAnchoredPos = rectTransform.anchoredPosition;

        canvasGroup.alpha = 0f;
        rectTransform.localScale = Vector3.zero;
    }

    public void PlayPopUp()
    {
        SoundManager.Play("reward");

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
        }
        playRoutine = StartCoroutine(AnimatePopUp());
    }

    private IEnumerator AnimatePopUp()
    {
        float elapsed = 0f;
        rectTransform.anchoredPosition = startAnchoredPos;
        rectTransform.localScale = Vector3.zero;
        canvasGroup.alpha = 1f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Smooth upward float
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);
            rectTransform.anchoredPosition = startAnchoredPos + new Vector2(0f, riseDistance * easeOut);

            // Bouncy pop scale
            float scale;
            if (t < 0.25f)
            {
                scale = Mathf.Lerp(0f, maxScale, t / 0.25f);
            }
            else if (t < 0.45f)
            {
                scale = Mathf.Lerp(maxScale, 1f, (t - 0.25f) / 0.2f);
            }
            else
            {
                scale = 1f;
            }
            rectTransform.localScale = new Vector3(scale, scale, 1f);

            // Smooth fade out at the end
            if (t > 0.65f)
            {
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
            }

            yield return null;
        }

        canvasGroup.alpha = 0f;
        rectTransform.localScale = Vector3.zero;
        rectTransform.anchoredPosition = startAnchoredPos;
        playRoutine = null;
    }
}