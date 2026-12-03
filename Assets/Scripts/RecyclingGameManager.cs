using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class TrashCategory
{
    public string categoryName;
    public List<Sprite> itemSprites;
}

public class RecyclingGameManager : MonoBehaviour
{
    [Header("Hero Display")]
    public Image heroImage;

    [Header("Boy Expressions")]
    public Sprite boyShocked;
    public Sprite boyHappy;
    public Sprite boySuperHappy;
    public Sprite boySad;
    public Sprite boyExitHappy; // رياكشن الولد المبسوط عند الخروج (اختياري)

    [Header("Girl Expressions")]
    public Sprite girlShocked;
    public Sprite girlHappy;
    public Sprite girlSuperHappy;
    public Sprite girlSad;
    public Sprite girlExitHappy; // رياكشن البنت المبسوط عند الخروج

    [Header("PopUp Effects")]
    public PopUpFeedback heartPopup;
    public PopUpFeedback starPopup;

    [Header("Park Trash & Bins Setup")]
    public List<DraggableTrash> trashSlots;
    public List<RectTransform> randomSpawnPoints;
    public RectTransform randomSpawnArea;
    public RectTransform spawnMinPoint;
    public RectTransform spawnMaxPoint;
    public float minSpacingBetweenTrash = 130f;
    public float minBinClearance = 80f;
    public List<RecyclingBin> recyclingBins;
    public List<TrashCategory> trashCategories;

    [Header("Live Score UI (2 Parts)")]
    public Text liveCorrectText;
    public Text liveParksCleanedText;

    [Header("Final Score UI (2 Parts)")]
    public GameObject finalScorePanel;
    public Text finalCorrectText;
    public Text finalParksCleanedText;

    [Header("Sound Effects (Optional)")]
    public AudioSource sfxSource;
    public AudioClip correctSfx;
    public AudioClip[] randomCorrectVoices;
    public AudioClip wrongSfx;
    public AudioClip[] randomWrongVoices;
    public AudioClip parkCleanedSfx;
    public AudioClip exitSfx;

    private int totalCorrectItems = 0;
    private int parksCleanedCount = 0;
    private int activeTrashRemaining = 0;
    private int lastVoiceIndex = -1;
    private int lastWrongVoiceIndex = -1;
    private bool isGirl = false;
    private bool isExiting = false;
    private bool isFirstRound = true;

    void Start()
    {
        string chosenHero = PlayerPrefs.GetString("SelectedCharacter", "Boy");
        isGirl = (chosenHero == "Girl");

        if (finalScorePanel != null)
        {
            finalScorePanel.SetActive(false);
        }

        if (trashSlots != null)
        {
            foreach (DraggableTrash slot in trashSlots)
            {
                if (slot != null)
                {
                    slot.gameManager = this;
                    slot.bins = recyclingBins;
                }
            }
        }

        UpdateScoreUI();
        SpawnParkTrashWave();
    }

    public bool IsGameFinished()
    {
        return isExiting;
    }

    public void SetShockedExpression()
    {
        if (isExiting || activeTrashRemaining <= 0) return;
        heroImage.sprite = isGirl ? girlShocked : boyShocked;
    }

    public bool OnTrashDroppedIntoBin(DraggableTrash trashItem, string itemCategory, string binCategory)
    {
        if (isExiting) return false;

        bool isMatch = itemCategory.Trim().ToLower() == binCategory.Trim().ToLower();

        if (isMatch)
        {
            trashItem.gameObject.SetActive(false);
            activeTrashRemaining--;
            totalCorrectItems++;

            if (activeTrashRemaining <= 0)
            {
                parksCleanedCount++;
                UpdateScoreUI();
                OnFullParkCleaned();
            }
            else
            {
                UpdateScoreUI();
                OnSingleItemSorted();
            }

            return true;
        }
        else
        {
            OnWrongBinDropped();
            return false;
        }
    }

    private void OnSingleItemSorted()
    {
        CancelInvoke(nameof(SetShockedExpression));
        heroImage.sprite = isGirl ? girlHappy : boyHappy;
        PlaySingleCorrectAudio();
        SoundManager.Play("trash_drop");

        if (totalCorrectItems % 2 == 1)
        {
            if (heartPopup != null) heartPopup.PlayPopUp();
            else if (starPopup != null) starPopup.PlayPopUp();
        }
        else
        {
            if (starPopup != null) starPopup.PlayPopUp();
            else if (heartPopup != null) heartPopup.PlayPopUp();
        }

        Invoke(nameof(SetShockedExpression), 1.1f);
    }

    private void OnFullParkCleaned()
    {
        CancelInvoke(nameof(SetShockedExpression));
        heroImage.sprite = isGirl ? girlSuperHappy : boySuperHappy;

        if (parkCleanedSfx != null)
        {
            PlaySfx(parkCleanedSfx, "fanfare");
        }
        else
        {
            PlaySingleCorrectAudio();
        }

        SoundManager.Play("trash_drop");

        if (heartPopup != null) heartPopup.PlayPopUp();
        if (starPopup != null) starPopup.PlayPopUp();

        Invoke(nameof(SpawnParkTrashWave), 1.8f);
    }

    private void PlaySingleCorrectAudio()
    {
        AudioClip chosenClip = PickRandomCorrectVoiceClip();
        if (chosenClip != null)
        {
            if (sfxSource != null)
            {
                sfxSource.Stop();
                sfxSource.PlayOneShot(chosenClip);
            }
            else
            {
                SoundManager.Play(chosenClip.name);
            }
            return;
        }

        PlaySfx(correctSfx, "correct");
    }

    private AudioClip PickRandomCorrectVoiceClip()
    {
        if (randomCorrectVoices == null || randomCorrectVoices.Length == 0) return null;

        List<AudioClip> validClips = new List<AudioClip>();
        foreach (AudioClip clip in randomCorrectVoices)
        {
            if (clip != null) validClips.Add(clip);
        }

        if (validClips.Count == 0) return null;

        int index;
        if (validClips.Count == 1)
        {
            index = 0;
        }
        else
        {
            index = Random.Range(0, validClips.Count);
            if (index == lastVoiceIndex)
            {
                index = (index + 1) % validClips.Count;
            }
        }

        lastVoiceIndex = index;
        return validClips[index];
    }

    private void OnWrongBinDropped()
    {
        CancelInvoke(nameof(SetShockedExpression));
        heroImage.sprite = isGirl ? girlSad : boySad;
        PlaySingleWrongAudio();

        Invoke(nameof(SetShockedExpression), 1.1f);
    }

    private void PlaySingleWrongAudio()
    {
        AudioClip chosenClip = PickRandomWrongVoiceClip();
        if (chosenClip != null)
        {
            if (sfxSource != null)
            {
                sfxSource.Stop();
                sfxSource.PlayOneShot(chosenClip);
            }
            else
            {
                SoundManager.Play(chosenClip.name);
            }
            return;
        }

        PlaySfx(wrongSfx, "wrong");
    }

    private AudioClip PickRandomWrongVoiceClip()
    {
        if (randomWrongVoices == null || randomWrongVoices.Length == 0) return null;

        List<AudioClip> validClips = new List<AudioClip>();
        foreach (AudioClip clip in randomWrongVoices)
        {
            if (clip != null) validClips.Add(clip);
        }

        if (validClips.Count == 0) return null;

        int index;
        if (validClips.Count == 1)
        {
            index = 0;
        }
        else
        {
            index = Random.Range(0, validClips.Count);
            if (index == lastWrongVoiceIndex)
            {
                index = (index + 1) % validClips.Count;
            }
        }

        lastWrongVoiceIndex = index;
        return validClips[index];
    }

    private void PlaySfx(AudioClip clip, string fallbackSound)
    {
        if (sfxSource != null && clip != null)
        {
            if (sfxSource.isPlaying) sfxSource.Stop();
            sfxSource.PlayOneShot(clip);
        }
        else
        {
            SoundManager.Play(fallbackSound);
        }
    }

    private void UpdateScoreUI()
    {
        if (liveCorrectText != null)
        {
            liveCorrectText.text = totalCorrectItems.ToString();
        }

        if (liveParksCleanedText != null)
        {
            liveParksCleanedText.text = parksCleanedCount.ToString();
        }
    }

    public void SpawnParkTrashWave()
    {
        if (isExiting || trashSlots == null || trashSlots.Count == 0 || trashCategories == null)
        {
            return;
        }

        List<TrashCategory> validCategories = new List<TrashCategory>();
        foreach (TrashCategory cat in trashCategories)
        {
            if (cat.itemSprites != null && cat.itemSprites.Count > 0)
            {
                validCategories.Add(cat);
            }
        }

        if (validCategories.Count == 0) return;

        List<Vector2> usedPositionsThisWave = new List<Vector2>();
        activeTrashRemaining = 0;

        int activeSlotCount = 0;
        foreach (DraggableTrash s in trashSlots)
        {
            if (s != null) activeSlotCount++;
        }

        int slotIndex = 0;
        for (int i = 0; i < trashSlots.Count; i++)
        {
            DraggableTrash slot = trashSlots[i];
            if (slot == null) continue;

            TrashCategory chosenCategory = validCategories[Random.Range(0, validCategories.Count)];
            Sprite chosenSprite = chosenCategory.itemSprites[Random.Range(0, chosenCategory.itemSprites.Count)];

            Vector2? newPos = null;

            if (!isFirstRound)
            {
                RectTransform slotRect = slot.GetComponent<RectTransform>();
                Vector2 pickedPos = GenerateSafePositionForSlot(slotRect, usedPositionsThisWave, slotIndex, Mathf.Max(1, activeSlotCount));
                newPos = pickedPos;
                usedPositionsThisWave.Add(pickedPos);
            }

            slotIndex++;
            slot.gameObject.SetActive(true);
            slot.SetupTrash(chosenSprite, chosenCategory.categoryName, newPos);
            activeTrashRemaining++;
        }

        isFirstRound = false;
        SetShockedExpression();
    }

    private Vector2 GenerateSafePositionForSlot(RectTransform slotRect, List<Vector2> usedPositions, int slotIndex, int totalSlots)
    {
        if (slotRect == null || slotRect.parent == null)
        {
            return Vector2.zero;
        }

        RectTransform parentRect = slotRect.parent as RectTransform;
        Canvas canvas = slotRect.GetComponentInParent<Canvas>();
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;

        int cols = Mathf.Max(2, Mathf.CeilToInt(Mathf.Sqrt(totalSlots * 1.5f)));
        int rows = Mathf.Max(2, Mathf.CeilToInt((float)totalSlots / cols));

        int col = slotIndex % cols;
        int row = (slotIndex / cols) % rows;

        float cellMinX = (float)col / cols;
        float cellMaxX = (float)(col + 1) / cols;
        float cellMinY = (float)row / rows;
        float cellMaxY = (float)(row + 1) / rows;

        float[] spacingSteps = { minSpacingBetweenTrash, minSpacingBetweenTrash * 0.75f, minSpacingBetweenTrash * 0.5f, 40f };

        foreach (float requiredSpacing in spacingSteps)
        {
            if (randomSpawnArea != null)
            {
                Rect r = randomSpawnArea.rect;
                for (int attempt = 0; attempt < 60; attempt++)
                {
                    float normX = (attempt < 35)
                        ? Random.Range(cellMinX, cellMaxX)
                        : Random.Range(0.05f, 0.95f);

                    float normY = (attempt < 35)
                        ? Random.Range(cellMinY, cellMaxY)
                        : Random.Range(0.05f, 0.95f);

                    float lx = Mathf.Lerp(r.xMin, r.xMax, normX);
                    float ly = Mathf.Lerp(r.yMin, r.yMax, normY);

                    Vector3 worldPt = randomSpawnArea.TransformPoint(new Vector3(lx, ly, 0f));
                    Vector3 localInParent = parentRect.InverseTransformPoint(worldPt);
                    Vector2 candidate = new Vector2(localInParent.x, localInParent.y);
                    Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(cam, worldPt);

                    if (IsFarEnough(candidate, usedPositions, requiredSpacing) && !IsOverAnyBinScreen(screenPt, cam))
                    {
                        return candidate;
                    }
                }
            }

            if (spawnMinPoint != null && spawnMaxPoint != null)
            {
                for (int attempt = 0; attempt < 60; attempt++)
                {
                    float tX = (attempt < 35)
                        ? Random.Range(cellMinX, cellMaxX)
                        : Random.Range(0.05f, 0.95f);

                    float tY = (attempt < 35)
                        ? Random.Range(cellMinY, cellMaxY)
                        : Random.Range(0.05f, 0.95f);

                    Vector3 worldPos = new Vector3(
                        Mathf.Lerp(spawnMinPoint.position.x, spawnMaxPoint.position.x, tX),
                        Mathf.Lerp(spawnMinPoint.position.y, spawnMaxPoint.position.y, tY),
                        spawnMinPoint.position.z
                    );

                    Vector3 localInParent = parentRect.InverseTransformPoint(worldPos);
                    Vector2 candidate = new Vector2(localInParent.x, localInParent.y);
                    Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(cam, worldPos);

                    if (IsFarEnough(candidate, usedPositions, requiredSpacing) && !IsOverAnyBinScreen(screenPt, cam))
                    {
                        return candidate;
                    }
                }
            }
        }

        return slotRect.anchoredPosition;
    }

    private bool IsOverAnyBinScreen(Vector2 candidateScreenPt, Camera cam)
    {
        if (recyclingBins == null || recyclingBins.Count == 0) return false;

        foreach (RecyclingBin bin in recyclingBins)
        {
            if (bin == null || bin.rectTransform == null || !bin.gameObject.activeInHierarchy) continue;

            Vector3[] corners = new Vector3[4];
            bin.rectTransform.GetWorldCorners(corners);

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

            minX -= minBinClearance;
            maxX += minBinClearance;
            minY -= minBinClearance;
            maxY += minBinClearance;

            if (candidateScreenPt.x >= minX && candidateScreenPt.x <= maxX &&
                candidateScreenPt.y >= minY && candidateScreenPt.y <= maxY)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsFarEnough(Vector2 candidate, List<Vector2> existing, float minDist)
    {
        foreach (Vector2 pos in existing)
        {
            if (Vector2.Distance(candidate, pos) < minDist)
            {
                return false;
            }
        }
        return true;
    }

    public void OnFinishAndExit()
    {
        if (isExiting)
        {
            BackToHub();
            return;
        }

        isExiting = true;
        CancelInvoke(nameof(SetShockedExpression));
        CancelInvoke(nameof(SpawnParkTrashWave));

        if (heroImage != null)
        {
            if (isGirl)
            {
                if (girlExitHappy != null) heroImage.sprite = girlExitHappy;
                else if (girlSuperHappy != null) heroImage.sprite = girlSuperHappy;
            }
            else
            {
                if (boyExitHappy != null) heroImage.sprite = boyExitHappy;
                else if (boySuperHappy != null) heroImage.sprite = boySuperHappy;
            }
        }

        PlaySfx(exitSfx, "win");

        if (trashSlots != null)
        {
            foreach (DraggableTrash slot in trashSlots)
            {
                if (slot != null) slot.gameObject.SetActive(false);
            }
        }

        if (finalScorePanel != null)
        {
            finalScorePanel.SetActive(true);
        }

        if (finalCorrectText != null)
        {
            finalCorrectText.text = totalCorrectItems.ToString();
        }

        if (finalParksCleanedText != null)
        {
            finalParksCleanedText.text = parksCleanedCount.ToString();
        }

        Invoke(nameof(BackToHub), 2.5f);
    }

    public void BackToHub()
    {
        SceneManager.LoadScene("GameHub");
    }
}