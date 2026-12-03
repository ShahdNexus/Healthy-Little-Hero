using UnityEngine;
using UnityEngine.SceneManagement;

public class StartMenuController : MonoBehaviour
{
    public void OpenCharacterSelect()
    {
        SoundManager.Play("start");
        SceneManager.LoadScene("CharacterSelect");
    }
}