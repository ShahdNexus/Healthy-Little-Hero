using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;

public class SoapController : MonoBehaviour
{
    [Header("Buttons")]
    public Button soapButton;
    public Button faucetCloseButton;
    public Button backButton;

    [Header("Normal Characters")]
    public GameObject boyCharacter;
    public GameObject girlCharacter;

    [Header("Empty Hands")]
    public GameObject boyHand;
    public GameObject girlHand;

    [Header("Holding Soap - No Foam")]
    public GameObject boyHoldingSoap;
    public GameObject girlHoldingSoap;

    [Header("Rubbing Hands - With Foam")]
    public GameObject boyRubbingHands;
    public GameObject girlRubbingHands;

    [Header("Animation Timing")]
    public float handSoapDuration = 2f;
    public float foamDuration = 1f;

    [Header("Score")]
    public TMP_Text liveScoreText;
    public PopUpFeedback heartPopup;
    public PopUpFeedback starPopup;

    [Header("Water")]
    public GameObject waterFlow;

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

    private Animator boyAnimator;
    private Animator girlAnimator;

    private bool isBoy;
    private bool soapUsed;
    private bool isRubbing;
    private bool hasWon;
    private bool backPressed;

    private int rubbingCount;
    private int totalScore;
    private int lastCompletedLoop;

    private const int maxRubbingCount = 5;
    private const int pointsPerRub = 5;

    void Start()
    {
        if (soapButton == null ||
            faucetCloseButton == null ||
            backButton == null ||
            boyCharacter == null || girlCharacter == null ||
            boyHand == null || girlHand == null ||
            boyHoldingSoap == null || girlHoldingSoap == null ||
            boyRubbingHands == null || girlRubbingHands == null ||
            liveScoreText == null || waterFlow == null ||
            happyBoy == null || happyGirl == null ||
            sadBoy == null || sadGirl == null)
        {
            Debug.LogError("SoapController: Assign all required references in Inspector!");
            enabled = false;
            return;
        }

        boyAnimator = boyRubbingHands.GetComponent<Animator>();
        girlAnimator = girlRubbingHands.GetComponent<Animator>();

        if (boyAnimator == null || girlAnimator == null)
        {
            Debug.LogError("Animator is missing from a rubbing character!");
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

        boyHoldingSoap.SetActive(false);
        girlHoldingSoap.SetActive(false);

        boyRubbingHands.SetActive(false);
        girlRubbingHands.SetActive(false);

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
        rubbingCount = 0;
        liveScoreText.text = "0";

        soapButton.interactable = true;

        soapButton.onClick.RemoveListener(UseSoap);
        soapButton.onClick.AddListener(UseSoap);

        faucetCloseButton.onClick.RemoveListener(TurnOffWater);
        faucetCloseButton.onClick.AddListener(TurnOffWater);

        backButton.onClick.RemoveListener(BackToHub);
        backButton.onClick.AddListener(BackToHub);
    }

    public void EnableWaterFlow()
    {
        if (backPressed || hasWon) return;

        if (waterFlow != null && !waterFlow.activeSelf)
        {
            waterFlow.SetActive(true);
        }
        SoundManager.StartLoop("water");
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

    void UseSoap()
    {
        if (soapUsed || backPressed || hasWon)
            return;

        soapUsed = true;
        soapButton.interactable = false;

        SoundManager.Play("soap");

        StartCoroutine(SoapSequence());
    }

    IEnumerator SoapSequence()
    {
        // Hide normal characters only when soap is used.
        boyCharacter.SetActive(false);
        girlCharacter.SetActive(false);

        boyHand.SetActive(false);
        girlHand.SetActive(false);

        // Show character holding soap without foam.
        if (isBoy)
            boyHoldingSoap.SetActive(true);
        else
            girlHoldingSoap.SetActive(true);

        yield return new WaitForSeconds(handSoapDuration);

        if (backPressed)
            yield break;

        boyHoldingSoap.SetActive(false);
        girlHoldingSoap.SetActive(false);

        // Show character with foam.
        if (isBoy)
            boyRubbingHands.SetActive(true);
        else
            girlRubbingHands.SetActive(true);

        yield return new WaitForSeconds(foamDuration);

        if (backPressed)
            yield break;

        StartRubbingAnimation();
    }

    void StartRubbingAnimation()
    {
        Animator currentAnimator = isBoy ? boyAnimator : girlAnimator;

        currentAnimator.enabled = true;
        currentAnimator.speed = 1f;
        currentAnimator.Play(0, 0, 0f);

        SoundManager.StartLoop("rub");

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

        isRubbing = true;

        Debug.Log("Rubbing animation started!");
    }

    void Update()
    {
        if (!isRubbing || backPressed)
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
                OnRubbingCycleCompleted();

                if (!isRubbing)
                    break;
            }
        }
    }

    void OnRubbingCycleCompleted()
    {
        if (rubbingCount >= maxRubbingCount)
            return;

        rubbingCount++;

        // Every completed rubbing cycle adds exactly 5 points.
        totalScore += pointsPerRub;

        liveScoreText.text = totalScore.ToString();

        if (rubbingCount % 2 == 1)
        {
            if (heartPopup != null)
                heartPopup.PlayPopUp();
        }
        else
        {
            if (starPopup != null)
                starPopup.PlayPopUp();
        }

        Debug.Log("Rubbing cycle: " + rubbingCount);
        Debug.Log("Score: " + totalScore);

        if (rubbingCount == maxRubbingCount)
        {
            isRubbing = false;

            Animator currentAnimator = isBoy ? boyAnimator : girlAnimator;
            currentAnimator.speed = 0f;

            SoundManager.StopLoop("rub");

            faucetCloseButton.gameObject.SetActive(true);
            faucetCloseButton.interactable = true;

            Debug.Log("25 points reached! Turn off the water.");
        }
    }

    void TurnOffWater()
    {
        if (rubbingCount < maxRubbingCount || hasWon)
            return;

        hasWon = true;

        waterFlow.SetActive(false);

        boyRubbingHands.SetActive(false);
        girlRubbingHands.SetActive(false);

        if (isBoy)
            happyBoy.SetActive(true);
        else
            happyGirl.SetActive(true);

        faucetCloseButton.gameObject.SetActive(false);

        SoundManager.StopLoop("rub");
        SoundManager.StopLoop("water");
        SoundManager.Play("faucet_off");
        SoundManager.Play("win");

        PlayClipOnVoiceSource(greatJobClip, "great_job");

        Debug.Log("You Won! Final Score: " + totalScore);
    }

    void BackToHub()
    {
        if (backPressed)
            return;

        backPressed = true;
        isRubbing = false;

        soapButton.interactable = false;
        faucetCloseButton.interactable = false;
        backButton.interactable = false;

        StopAllCoroutines();

        SoundManager.StopLoop("rub");
        SoundManager.StopLoop("water");

        if (hasWon || rubbingCount >= maxRubbingCount)
        {
            PlayClipOnVoiceSource(exitClip, "exit");
            StartCoroutine(ReturnToHubAfterDelay(exitDelay));
            return;
        }

        SoundManager.Play("sad");
        PlayClipOnVoiceSource(oopsClip, "oops");

        boyCharacter.SetActive(false);
        girlCharacter.SetActive(false);

        boyHand.SetActive(false);
        girlHand.SetActive(false);

        boyHoldingSoap.SetActive(false);
        girlHoldingSoap.SetActive(false);

        boyRubbingHands.SetActive(false);
        girlRubbingHands.SetActive(false);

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
}