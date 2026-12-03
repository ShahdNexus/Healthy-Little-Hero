using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameHubController : MonoBehaviour
{
    [Header("Selected Hero Display")]
    public Image heroDisplayImage;
    public Sprite boySprite;
    public Sprite girlSprite;

    void Start()
    {
        // Reads the selected character saved from the previous scene
        string chosenHero = PlayerPrefs.GetString("SelectedCharacter", "Boy");

        if (chosenHero == "Girl")
        {
            heroDisplayImage.sprite = girlSprite;
        }
        else
        {
            heroDisplayImage.sprite = boySprite;
        }
    }

    public void OpenKitchenGame()
    {
        SoundManager.Play("whoosh");
        SceneManager.LoadScene("KitchenGame");
    }

    public void OpenRecyclingGame()
    {
        SoundManager.Play("whoosh");
        SceneManager.LoadScene("RecyclingGame");
    }

    public void OpenHygieneGame()
    {
        SoundManager.Play("whoosh");
        SceneManager.LoadScene("HygieneGame");
    }

    public void OpenBrushingTeethGame()
    {
        SoundManager.Play("whoosh");
        SceneManager.LoadScene("BrushingTeethGame");
    }
}