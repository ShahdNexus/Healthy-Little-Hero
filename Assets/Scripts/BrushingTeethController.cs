using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

public class BrushingTeethController : MonoBehaviour
{
    [Header("Buttons")]
    public Button toothbrushButton;
    public Button faucetCloseButton;
    public Button backButton;

    [Header("Normal Characters")]
    public GameObject boyCharacter;
    public GameObject girlCharacter;

    [Header("Empty Hands")]
    public GameObject boyHand;
    public GameObject girlHand;

    [Header("Holding Toothbrush - With Toothpaste")]
    public GameObject boyHoldingToothbrush;
    public GameObject girlHoldingToothbrush;

    [Header("Brushing Teeth - With Foam")]
    public GameObject boyBrushingTeeth;
    public GameObject girlBrushingTeeth;

    [Header("Animation Timing")]
    public float holdToothbrushDuration = 2f;
    public float foamDuration = 1f;

    [Header("Score")]
    public TMP_Text liveScoreText;
    public PopUpFeedback heartPopup;
    public PopUpFeedback starPopup;

    [Header("Water")]
    public GameObject waterFlow;

    [Header("Mirror")]
    public Image mirrorImage;
    public Sprite boyMirrorSad;
    public Sprite girlMirrorSad;
    public Sprite boyMirrorHappy;
    public Sprite girlMirrorHappy;
    public float mirrorPopDuration = 0.35f;
    public float sadMirrorDelay = 0.3f;
    public float happyMirrorDelay = 0.6f;

    [Header("Result Characters")]
    public GameObject happyBoy;
    public GameObject happyGirl;
    public GameObject sadBoy;
    public GameObject sadGirl;

    [Header("Voice & Exit Sound Effects")]
    public AudioSource voiceSource;
    public AudioClip greatJobClip;
    public AudioClip oopsClip;
    public AudioClip exitClip;
    public float exitDelay = 1.5f;

    private Coroutine mirrorRoutine;

    private Animator boyAnimator;
    private Animator girlAnimator;

    private bool isBoy;
    private bool toothbrushUsed;
    private bool isBrushing;
    private bool hasWon;
    private bool backPressed;

    private int brushingCount;
    private int totalScore;
    private int lastCompletedLoop;

    private const int maxBrushingCount = 5;
    private const int pointsPerBrush = 5;

    void Start()
    {
        if (toothbrushButton == null ||
            faucetCloseButton == null ||
            backButton == null ||
            boyCharacter == null || girlCharacter == null ||
            boyHand == null || girlHand == null ||
            boyHoldingToothbrush == null || girlHoldingToothbrush == null ||
            boyBrushingTeeth == null || girlBrushingTeeth == null ||
            liveScoreText == null || waterFlow == null ||
            happyBoy == null || happyGirl == null ||
            sadBoy == null || sadGirl == null)
        {
            Debug.LogError("BrushingTeethController: Assign all required references in Inspector!");
            enabled = false;
            return;
        }

        boyAnimator = boyBrushingTeeth.GetComponent<Animator>();
        girlAnimator = girlBrushingTeeth.GetComponent<Animator>();

        if (boyAnimator == null || girlAnimator == null)
        {
            Debug.LogError("Animator is missing from a brushing character!");
            enabled = false;
            return;
        }

        isBoy = PlayerPrefs.GetString("SelectedCharacter", "Boy") == "Boy";

        // Show the selected normal character at the sink.
        boyCharacter.SetActive(isBoy);
        girlCharacter.SetActive(!isBoy);

        // Hide other character stages.
        boyHand.SetActive(false);
        girlHand.SetActive(false);

        boyHoldingToothbrush.SetActive(false);
        girlHoldingToothbrush.SetActive(false);

        boyBrushingTeeth.SetActive(false);
        girlBrushingTeeth.SetActive(false);

        happyBoy.SetActive(false);
        happyGirl.SetActive(false);
        sadBoy.SetActive(false);
        sadGirl.SetActive(false);

        boyAnimator.enabled = false;
        girlAnimator.enabled = false;

        waterFlow.SetActive(false);
        faucetCloseButton.gameObject.SetActive(false);

        PreparePopup(heartPopup);
        PreparePopup(starPopup);

        totalScore = 0;
        brushingCount = 0;
        liveScoreText.text = "0";

        toothbrushButton.interactable = true;

        PrepareSadMirror();

        toothbrushButton.onClick.RemoveListener(UseToothbrush);
        toothbrushButton.onClick.AddListener(UseToothbrush);

        faucetCloseButton.onClick.RemoveListener(TurnOffWater);
        faucetCloseButton.onClick.AddListener(TurnOffWater);

        backButton.onClick.RemoveListener(BackToHub);
        backButton.onClick.AddListener(BackToHub);
    }

    void PreparePopup(PopUpFeedback popup)
    {
        if (popup == null)
        {
            Debug.LogError("Popup is not assigned!");
            return;
        }

        popup.gameObject.SetActive(true);

        CanvasGroup group = popup.GetComponent<CanvasGroup>();

        if (group != null)
        {
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
    }

    void UseToothbrush()
    {
        if (toothbrushUsed || backPressed || hasWon)
            return;

        toothbrushUsed = true;
        toothbrushButton.interactable = false;

        SoundManager.Play("toothbrush_pick");
        HideMirror();

        StartCoroutine(ToothbrushSequence());
    }

    IEnumerator ToothbrushSequence()
    {
        // Hide normal characters only when the toothbrush is used.
        boyCharacter.SetActive(false);
        girlCharacter.SetActive(false);

        boyHand.SetActive(false);
        girlHand.SetActive(false);

        // Show character holding the toothbrush with toothpaste.
        if (isBoy)
            boyHoldingToothbrush.SetActive(true);
        else
            girlHoldingToothbrush.SetActive(true);

        yield return new WaitForSeconds(holdToothbrushDuration);

        if (backPressed)
            yield break;

        boyHoldingToothbrush.SetActive(false);
        girlHoldingToothbrush.SetActive(false);

        // Show character brushing teeth with foam.
        if (isBoy)
            boyBrushingTeeth.SetActive(true);
        else
            girlBrushingTeeth.SetActive(true);

        yield return new WaitForSeconds(foamDuration);

        if (backPressed)
            yield break;

        StartBrushingAnimation();
    }

    void StartBrushingAnimation()
    {
        Animator currentAnimator = isBoy ? boyAnimator : girlAnimator;

        currentAnimator.enabled = true;
        currentAnimator.speed = 1f;
        currentAnimator.Play(0, 0, 0f);

        SoundManager.StartLoop("brush");

        lastCompletedLoop = 0;

        StartCoroutine(BeginCountingAfterAnimationStarts());
    }

    IEnumerator BeginCountingAfterAnimationStarts()
    {
        yield return null;

        Animator currentAnimator = isBoy ? boyAnimator : girlAnimator;

        AnimatorStateInfo state =
            currentAnimator.GetCurrentAnimatorStateInfo(0);

        lastCompletedLoop = Mathf.FloorToInt(state.normalizedTime);

        isBrushing = true;

        Debug.Log("Brushing animation started!");
    }

    void Update()
    {
        if (!isBrushing || backPressed)
            return;

        Animator currentAnimator = isBoy ? boyAnimator : girlAnimator;

        if (currentAnimator == null || !currentAnimator.enabled)
            return;

        AnimatorStateInfo state =
            currentAnimator.GetCurrentAnimatorStateInfo(0);

        int completedLoops = Mathf.FloorToInt(state.normalizedTime);

        if (completedLoops > lastCompletedLoop)
        {
            int newLoops = completedLoops - lastCompletedLoop;
            lastCompletedLoop = completedLoops;

            for (int i = 0; i < newLoops; i++)
            {
                OnBrushingCycleCompleted();

                if (!isBrushing)
                    break;
            }
        }
    }

    void OnBrushingCycleCompleted()
    {
        if (brushingCount >= maxBrushingCount)
            return;

        brushingCount++;

        // Every completed brushing cycle adds exactly 5 points.
        totalScore += pointsPerBrush;

        liveScoreText.text = totalScore.ToString();

        if (brushingCount % 2 == 1)
        {
            if (heartPopup != null)
                heartPopup.PlayPopUp();
        }
        else
        {
            if (starPopup != null)
                starPopup.PlayPopUp();
        }

        Debug.Log("Brushing cycle: " + brushingCount);
        Debug.Log("Score: " + totalScore);

        if (brushingCount == maxBrushingCount)
        {
            isBrushing = false;

            Animator currentAnimator = isBoy ? boyAnimator : girlAnimator;
            currentAnimator.speed = 0f;

            SoundManager.StopLoop("brush");

            faucetCloseButton.gameObject.SetActive(true);
            faucetCloseButton.interactable = true;

            Debug.Log("25 points reached! Turn off the water.");
        }
    }

    void TurnOffWater()
    {
        if (brushingCount < maxBrushingCount || hasWon)
            return;

        hasWon = true;

        waterFlow.SetActive(false);

        boyBrushingTeeth.SetActive(false);
        girlBrushingTeeth.SetActive(false);

        if (isBoy)
            happyBoy.SetActive(true);
        else
            happyGirl.SetActive(true);

        faucetCloseButton.gameObject.SetActive(false);

        SoundManager.StopLoop("brush");
        SoundManager.StopLoop("water");
        SoundManager.Play("faucet_off");
        SoundManager.Play("win");

        PlayClipOnVoiceSource(greatJobClip, "great_job");

        if (mirrorRoutine != null)
            StopCoroutine(mirrorRoutine);

        mirrorRoutine = StartCoroutine(ShowHappyMirror());

        Debug.Log("You Won! Final Score: " + totalScore);
    }

    void BackToHub()
    {
        if (backPressed)
            return;

        backPressed = true;
        isBrushing = false;

        toothbrushButton.interactable = false;
        faucetCloseButton.interactable = false;
        backButton.interactable = false;

        StopAllCoroutines();

        SoundManager.StopLoop("brush");
        SoundManager.StopLoop("water");

        if (hasWon || brushingCount >= maxBrushingCount)
        {
            PlayClipOnVoiceSource(exitClip, "exit");
            StartCoroutine(ReturnToHubAfterDelay(exitDelay));
            return;
        }

        SoundManager.Play("sad");
        PlayClipOnVoiceSource(oopsClip, "oops");

        if (mirrorImage != null)
            mirrorImage.gameObject.SetActive(false);

        boyCharacter.SetActive(false);
        girlCharacter.SetActive(false);

        boyHand.SetActive(false);
        girlHand.SetActive(false);

        boyHoldingToothbrush.SetActive(false);
        girlHoldingToothbrush.SetActive(false);

        boyBrushingTeeth.SetActive(false);
        girlBrushingTeeth.SetActive(false);

        waterFlow.SetActive(false);

        if (isBoy)
            sadBoy.SetActive(true);
        else
            sadGirl.SetActive(true);

        StartCoroutine(ReturnToHubAfterDelay(Mathf.Max(exitDelay, 2f)));
    }

    private void PlayClipOnVoiceSource(AudioClip clip, string fallbackResourceName)
    {
        if (clip != null)
        {
            if (voiceSource != null)
            {
                voiceSource.Stop();
                voiceSource.PlayOneShot(clip);
            }
            else
            {
                AudioSource fallbackSource = GetComponent<AudioSource>();
                if (fallbackSource == null)
                {
                    fallbackSource = gameObject.AddComponent<AudioSource>();
                    fallbackSource.playOnAwake = false;
                }
                fallbackSource.Stop();
                fallbackSource.PlayOneShot(clip);
            }
            return;
        }

        SoundManager.Play(fallbackResourceName);
    }

    IEnumerator ReturnToHubAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene("GameHub");
    }

    // ---------------- Mirror ----------------

    void PrepareSadMirror()
    {
        if (mirrorImage == null)
            return;

        Sprite sadSprite = isBoy ? boyMirrorSad : girlMirrorSad;

        if (sadSprite != null)
            mirrorImage.sprite = sadSprite;

        mirrorImage.raycastTarget = false;
        mirrorImage.transform.localScale = Vector3.zero;
        mirrorImage.gameObject.SetActive(true);

        mirrorRoutine = StartCoroutine(ShowSadMirrorWhenVisible());
    }

    IEnumerator ShowSadMirrorWhenVisible()
    {
        // The sink view (and the mirror inside it) appears after the bathroom intro.
        yield return new WaitUntil(() => mirrorImage.gameObject.activeInHierarchy);
        yield return new WaitForSeconds(sadMirrorDelay);

        if (toothbrushUsed || backPressed || hasWon)
            yield break;

        SoundManager.Play("mirror_sad");
        yield return PopMirror(0f, 1f);
    }

    IEnumerator ShowHappyMirror()
    {
        if (mirrorImage == null)
            yield break;

        Sprite happySprite = isBoy ? boyMirrorHappy : girlMirrorHappy;

        if (happySprite != null)
            mirrorImage.sprite = happySprite;

        mirrorImage.transform.localScale = Vector3.zero;
        mirrorImage.gameObject.SetActive(true);

        yield return new WaitForSeconds(happyMirrorDelay);

        SoundManager.Play("sparkle");
        yield return PopMirror(0f, 1f);
    }

    void HideMirror()
    {
        if (mirrorImage == null || !mirrorImage.gameObject.activeInHierarchy)
            return;

        if (mirrorRoutine != null)
            StopCoroutine(mirrorRoutine);

        mirrorRoutine = StartCoroutine(HideMirrorRoutine());
    }

    IEnumerator HideMirrorRoutine()
    {
        yield return PopMirror(mirrorImage.transform.localScale.x, 0f);

        if (!hasWon)
            mirrorImage.gameObject.SetActive(false);
    }

    IEnumerator PopMirror(float from, float to)
    {
        Transform mirror = mirrorImage.transform;
        float elapsed = 0f;

        while (elapsed < mirrorPopDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / mirrorPopDuration);

            float scale;
            if (to > from)
            {
                // Small bounce when appearing.
                float overshoot = 1.70158f;
                float p = t - 1f;
                scale = Mathf.LerpUnclamped(from, to, 1f + p * p * ((overshoot + 1f) * p + overshoot));
            }
            else
            {
                scale = Mathf.Lerp(from, to, t * t);
            }

            mirror.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        mirror.localScale = new Vector3(to, to, 1f);
    }
}