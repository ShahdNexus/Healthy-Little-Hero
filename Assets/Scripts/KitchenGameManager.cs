using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class FoodItemData
{
    public Sprite foodSprite;
    public bool isHealthy = true;
}

public class KitchenGameManager : MonoBehaviour
{
    [Header("Hero Display")]
    public Image heroImage;
    public RectTransform mouthDropZone;

    [Header("Boy Expressions")]
    public Sprite boyDefault;
    public Sprite boyHappy;
    public Sprite boySuperHappy;
    public Sprite boySad;
    public Sprite boyExitHappy;

    [Header("Girl Expressions")]
    public Sprite girlDefault;
    public Sprite girlHappy;
    public Sprite girlSuperHappy;
    public Sprite girlSad;
    public Sprite girlExitHappy;

    [Header("Food Slots & Folders/Lists")]
    public List<DraggableFood> foodSlots;
    public List<Sprite> healthyFoodSprites;
    public List<Sprite> unhealthyFoodSprites;
    public List<FoodItemData> foodPool;
    public bool pairOneHealthyAndOneUnhealthy = true;
    public bool refreshFoodOnDrop = true;

    [Header("PopUp Effects")]
    public PopUpFeedback heartPopup;
    public PopUpFeedback starPopup;

    [Header("Score & Milestone UI")]
    public Text scoreText;
    public int healthyPoints = 1;
    public int unhealthyPenalty = 1;
    public int superHappyEveryHealthyCount = 5;

    [Header("Sound Effects (Optional)")]
    public AudioSource sfxSource;
    public AudioClip correctSfx;
    public AudioClip[] randomCorrectVoices;
    public AudioClip wrongSfx;
    public AudioClip[] randomWrongVoices;
    public AudioClip superHappySfx;
    public AudioClip exitSfx;

    [Header("Exit Settings")]
    public string hubSceneName = "GameHub";
    public float exitDelay = 2.5f;

    private int score = 0;
    private int healthyCount = 0;
    private int lastCorrectVoiceIndex = -1;
    private int lastWrongVoiceIndex = -1;
    private bool isGirl = false;
    private bool isExiting = false;

    void Start()
    {
        string chosenHero = PlayerPrefs.GetString("SelectedCharacter", "Boy");
        isGirl = (chosenHero == "Girl");

        AutoFindMouthIfMissing();
        SetupFoodSlots();
        PopulateAllFoodSlots();
        UpdateScoreUI();
        SetDefaultExpression();
    }

    private void AutoFindMouthIfMissing()
    {
        if (mouthDropZone != null) return;

        Transform[] allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in allTransforms)
        {
            if (t.name.ToLower().Contains("mouth"))
            {
                mouthDropZone = t.GetComponent<RectTransform>();
                if (mouthDropZone != null) break;
            }
        }
    }

    private void SetupFoodSlots()
    {
        if (foodSlots == null || foodSlots.Count == 0)
        {
            DraggableFood[] foundFoods = FindObjectsByType<DraggableFood>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foodSlots = new List<DraggableFood>(foundFoods);
        }

        foreach (DraggableFood slot in foodSlots)
        {
            if (slot == null) continue;

            slot.gameManager = this;
            if (mouthDropZone != null)
            {
                slot.mouthDropZone = mouthDropZone;
            }
        }
    }

    public void PopulateAllFoodSlots()
    {
        if (foodSlots == null || foodSlots.Count == 0) return;

        List<DraggableFood> activeSlots = new List<DraggableFood>();
        foreach (DraggableFood s in foodSlots)
        {
            if (s != null) activeSlots.Add(s);
        }

        if (activeSlots.Count == 0) return;

        bool hasHealthyList = healthyFoodSprites != null && healthyFoodSprites.Count > 0;
        bool hasUnhealthyList = unhealthyFoodSprites != null && unhealthyFoodSprites.Count > 0;

        if (hasHealthyList && hasUnhealthyList && pairOneHealthyAndOneUnhealthy)
        {
            int healthySlotIndex = Random.Range(0, activeSlots.Count);

            for (int i = 0; i < activeSlots.Count; i++)
            {
                DraggableFood slot = activeSlots[i];
                if (activeSlots.Count == 2)
                {
                    bool assignHealthy = (i == healthySlotIndex);
                    Sprite sp = assignHealthy ? GetRandomSprite(healthyFoodSprites) : GetRandomSprite(unhealthyFoodSprites);
                    slot.SetupFood(sp, assignHealthy);
                }
                else
                {
                    bool assignHealthy = (i % 2 == 0) ? (Random.value > 0.5f) : (Random.value <= 0.5f);
                    Sprite sp = assignHealthy ? GetRandomSprite(healthyFoodSprites) : GetRandomSprite(unhealthyFoodSprites);
                    slot.SetupFood(sp, assignHealthy);
                }
            }
        }
        else if (hasHealthyList || hasUnhealthyList)
        {
            for (int i = 0; i < activeSlots.Count; i++)
            {
                DraggableFood slot = activeSlots[i];
                bool pickHealthy = hasHealthyList && (!hasUnhealthyList || Random.value > 0.5f);
                Sprite sp = pickHealthy ? GetRandomSprite(healthyFoodSprites) : GetRandomSprite(unhealthyFoodSprites);
                slot.SetupFood(sp, pickHealthy);
            }
        }
        else if (foodPool != null && foodPool.Count > 0)
        {
            for (int i = 0; i < activeSlots.Count; i++)
            {
                DraggableFood slot = activeSlots[i];
                FoodItemData item = foodPool[Random.Range(0, foodPool.Count)];
                if (item != null)
                {
                    slot.SetupFood(item.foodSprite, item.isHealthy);
                }
            }
        }
        else
        {
            for (int i = 0; i < activeSlots.Count; i++)
            {
                activeSlots[i].ResetPosition();
            }
        }
    }

    private Sprite GetRandomSprite(List<Sprite> list)
    {
        if (list == null || list.Count == 0) return null;
        return list[Random.Range(0, list.Count)];
    }

    public bool IsGameFinished()
    {
        return isExiting;
    }

    public void SetDefaultExpression()
    {
        if (isExiting || heroImage == null) return;
        heroImage.sprite = isGirl ? girlDefault : boyDefault;
    }

    public void OnFoodDropped(bool isHealthy)
    {
        if (isExiting) return;

        if (isHealthy)
        {
            OnHealthyFoodSelected();
        }
        else
        {
            OnUnhealthyFoodSelected();
        }

        if (refreshFoodOnDrop)
        {
            PopulateAllFoodSlots();
        }
    }

    public void OnHealthyFoodSelected()
    {
        if (isExiting) return;

        score += healthyPoints;
        healthyCount++;
        UpdateScoreUI();

        bool hitSuperHappyMilestone = superHappyEveryHealthyCount > 0 && (healthyCount % superHappyEveryHealthyCount == 0);

        CancelInvoke(nameof(SetDefaultExpression));
        if (heroImage != null)
        {
            if (hitSuperHappyMilestone)
            {
                heroImage.sprite = isGirl
                    ? (girlSuperHappy != null ? girlSuperHappy : girlHappy)
                    : (boySuperHappy != null ? boySuperHappy : boyHappy);
            }
            else
            {
                heroImage.sprite = isGirl ? girlHappy : boyHappy;
            }
        }

        if (hitSuperHappyMilestone && superHappySfx != null && sfxSource != null)
        {
            sfxSource.Stop();
            sfxSource.PlayOneShot(superHappySfx);
        }
        else
        {
            PlaySingleVoiceOrFallback(randomCorrectVoices, ref lastCorrectVoiceIndex, correctSfx, "correct");
        }

        if (hitSuperHappyMilestone)
        {
            if (heartPopup != null) heartPopup.PlayPopUp();
            if (starPopup != null) starPopup.PlayPopUp();
        }
        else if (healthyCount % 2 == 1)
        {
            if (heartPopup != null) heartPopup.PlayPopUp();
            else if (starPopup != null) starPopup.PlayPopUp();
        }
        else
        {
            if (starPopup != null) starPopup.PlayPopUp();
            else if (heartPopup != null) heartPopup.PlayPopUp();
        }

        Invoke(nameof(SetDefaultExpression), hitSuperHappyMilestone ? 1.5f : 1.1f);
    }

    public void OnUnhealthyFoodSelected()
    {
        if (isExiting) return;

        score = Mathf.Max(0, score - unhealthyPenalty);
        UpdateScoreUI();

        CancelInvoke(nameof(SetDefaultExpression));
        if (heroImage != null)
        {
            heroImage.sprite = isGirl ? girlSad : boySad;
        }

        PlaySingleVoiceOrFallback(randomWrongVoices, ref lastWrongVoiceIndex, wrongSfx, "wrong");

        Invoke(nameof(SetDefaultExpression), 1.1f);
    }

    private void PlaySingleVoiceOrFallback(AudioClip[] voiceList, ref int lastIndex, AudioClip fallbackClip, string fallbackName)
    {
        AudioClip chosen = PickRandomClip(voiceList, ref lastIndex);
        if (chosen != null)
        {
            if (sfxSource != null)
            {
                sfxSource.Stop();
                sfxSource.PlayOneShot(chosen);
            }
            else
            {
                SoundManager.Play(chosen.name);
            }
            return;
        }

        if (sfxSource != null && fallbackClip != null)
        {
            sfxSource.Stop();
            sfxSource.PlayOneShot(fallbackClip);
        }
        else
        {
            SoundManager.Play(fallbackName);
        }
    }

    private AudioClip PickRandomClip(AudioClip[] pool, ref int lastIndex)
    {
        if (pool == null || pool.Length == 0) return null;

        List<AudioClip> valid = new List<AudioClip>();
        foreach (AudioClip clip in pool)
        {
            if (clip != null) valid.Add(clip);
        }

        if (valid.Count == 0) return null;

        int nextIndex;
        if (valid.Count == 1)
        {
            nextIndex = 0;
        }
        else
        {
            nextIndex = Random.Range(0, valid.Count);
            if (nextIndex == lastIndex)
            {
                nextIndex = (nextIndex + 1) % valid.Count;
            }
        }

        lastIndex = nextIndex;
        return valid[nextIndex];
    }

    private void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = score.ToString();
        }
    }

    public void OnFinishAndExit()
    {
        if (isExiting)
        {
            BackToHub();
            return;
        }

        isExiting = true;
        CancelInvoke(nameof(SetDefaultExpression));

        if (heroImage != null)
        {
            if (isGirl)
            {
                if (girlExitHappy != null) heroImage.sprite = girlExitHappy;
                else if (girlSuperHappy != null) heroImage.sprite = girlSuperHappy;
                else if (girlHappy != null) heroImage.sprite = girlHappy;
            }
            else
            {
                if (boyExitHappy != null) heroImage.sprite = boyExitHappy;
                else if (boySuperHappy != null) heroImage.sprite = boySuperHappy;
                else if (boyHappy != null) heroImage.sprite = boyHappy;
            }
        }

        if (sfxSource != null && exitSfx != null)
        {
            sfxSource.Stop();
            sfxSource.PlayOneShot(exitSfx);
        }
        else
        {
            SoundManager.Play("win");
        }

        Invoke(nameof(BackToHub), exitDelay);
    }

    public void BackToHub()
    {
        SceneManager.LoadScene(hubSceneName);
    }
}