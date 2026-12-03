
using UnityEngine;

public class HygieneCharacterController : MonoBehaviour
{
    [Header("Bathroom Backgrounds")]
    public GameObject boyBackground;
    public GameObject girlBackground;

    [Header("Characters - Back View")]
    public GameObject boyCharacterBack;
    public GameObject girlCharacterBack;

    void Start()
    {
        UpdateCharacter();
    }

    void UpdateCharacter()
    {
        string selectedCharacter =
            PlayerPrefs.GetString("SelectedCharacter", "Boy");

        Debug.Log("Selected Character: " + selectedCharacter);

        bool isBoy = selectedCharacter == "Boy";
        bool isGirl = selectedCharacter == "Girl";

        if (boyBackground != null)
            boyBackground.SetActive(isBoy);

        if (girlBackground != null)
            girlBackground.SetActive(isGirl);

        if (boyCharacterBack != null)
            boyCharacterBack.SetActive(isBoy);

        if (girlCharacterBack != null)
            girlCharacterBack.SetActive(isGirl);

        if (!isBoy && !isGirl)
        {
            Debug.LogWarning("Invalid character selection: " + selectedCharacter);
        }
    }
}
