
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CharacterSelectController : MonoBehaviour
{
    public Image boyImage;
    public Image girlImage;

    [Header("Character Glow")]
    public GameObject boyGlow;
    public GameObject girlGlow;

    private string chosenHero = "Boy";
    private bool selectionReady;

    private Vector3 boyTargetScale;
    private Vector3 girlTargetScale;

    void Start()
    {
        SelectBoy();
        selectionReady = true;
    }

    void Update()
    {
        if (boyImage != null)
        {
            boyImage.transform.localScale = Vector3.Lerp(
                boyImage.transform.localScale,
                boyTargetScale,
                Time.deltaTime * 10f
            );
        }

        if (girlImage != null)
        {
            girlImage.transform.localScale = Vector3.Lerp(
                girlImage.transform.localScale,
                girlTargetScale,
                Time.deltaTime * 10f
            );
        }
    }

    public void SelectBoy()
    {
        chosenHero = "Boy";

        if (selectionReady)
            SoundManager.Play("select");

        Debug.Log("Boy Selected");

        if (boyImage != null)
        {
            boyImage.color = Color.white;
            boyTargetScale = new Vector3(1.15f, 1.15f, 1f);
        }

        if (boyGlow != null)
            boyGlow.SetActive(true);

        if (girlImage != null)
        {
            girlImage.color = new Color(0.55f, 0.55f, 0.55f);
            girlTargetScale = new Vector3(0.95f, 0.95f, 1f);
        }

        if (girlGlow != null)
            girlGlow.SetActive(false);
    }

    public void SelectGirl()
    {
        chosenHero = "Girl";

        if (selectionReady)
            SoundManager.Play("select");

        Debug.Log("Girl Selected");

        if (girlImage != null)
        {
            girlImage.color = Color.white;
            girlTargetScale = new Vector3(1.15f, 1.15f, 1f);
        }

        if (girlGlow != null)
            girlGlow.SetActive(true);

        if (boyImage != null)
        {
            boyImage.color = new Color(0.55f, 0.55f, 0.55f);
            boyTargetScale = new Vector3(0.95f, 0.95f, 1f);
        }

        if (boyGlow != null)
            boyGlow.SetActive(false);
    }

    public void ConfirmAndContinue()
    {
        PlayerPrefs.SetString("SelectedCharacter", chosenHero);
        PlayerPrefs.Save();

        Debug.Log("Saved Character = " + PlayerPrefs.GetString("SelectedCharacter"));

        SoundManager.Play("start");
        SceneManager.LoadScene("GameHub");
    }
}
